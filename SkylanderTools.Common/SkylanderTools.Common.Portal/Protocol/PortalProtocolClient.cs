using System.Diagnostics;

using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal.Protocol;

/// <inheritdoc cref="IPortalProtocolClient"/>
internal sealed class PortalProtocolClient(IPortalDeviceTransport transport, PortalWriteTiming? timing = null) : IPortalProtocolClient
{
    private readonly PortalWriteTiming _timing = timing ?? PortalWriteTiming.Default;

    private const int DumpSize = 1024;
    private const int HandshakeRepeatCount = 10;

    // Status reports stream in continuously; reading only the first buffered one returns stale
    // state, so drain with a short timeout until the buffer is momentarily empty and keep the last.
    private const int StatusDrainTimeoutMs = 12;
    private const int StatusDrainMaxReads = 4096;
    private const int ChangeBits = 0b10101010;

    // Block replies are solicited and arrive quickly; a resend covers the rare race where the
    // reply wasn't ready yet when the read window closed.
    private const int BlockReadTimeoutMs = 60;
    private const int BlockDrainPerSend = 24;
    private const int ReadBlockSendAttempts = 4;

    public bool IsOpen => transport.IsOpen;

    public bool Connect()
    {
        if (!transport.TryOpen())
            return false;

        SendWakeHandshake();
        return true;
    }

    public void Disconnect() => transport.Close();

    public void SendWakeHandshake()
    {
        var wake = PortalCommandBuilder.BuildWake();
        for (var i = 0; i < HandshakeRepeatCount; i++)
        {
            transport.Write(wake);
        }

        var activate = PortalCommandBuilder.BuildActivate();
        for (var i = 0; i < HandshakeRepeatCount; i++)
        {
            transport.Write(activate);
        }
    }

    public PortalStatus PollStatus()
    {
        transport.Write(PortalCommandBuilder.BuildStatusPoll());

        // Drain the whole backlog and keep the newest status; leftover command replies parse to
        // Unknown and are skipped. The marks for just added and removed figures are only reported once,
        // so those of the older reports are kept as well.
        var latest = new PortalStatus(PortalState.Unknown, 0);
        var changes = 0;
        for (var attempt = 0; attempt < StatusDrainMaxReads; attempt++)
        {
            if (!transport.TryRead(out var response, StatusDrainTimeoutMs))
                break; // buffer momentarily empty -> we've caught up to the live stream

            var status = PortalResponseParser.ParseStatus(response);
            if (status.State == PortalState.Unknown)
                continue;

            latest = status;
            changes |= status.PresenceMask & ChangeBits;
        }
        return latest with { PresenceMask = (byte)(latest.PresenceMask | changes) };
    }

    public byte[]? ReadIdentity(int slotZeroBased) => ReadBlock(slotZeroBased, 0);

    public byte[] ReadFullDump(int slotZeroBased)
    {
        var dump = new byte[DumpSize];
        for (var page = 0; page < MifareBlocks.Count; page++)
        {
            var block = ReadBlock(slotZeroBased, page)
                ?? throw new PortalIOException($"Failed to read page {page} from the portal.");
            Array.Copy(block, 0, dump, page * MifareBlocks.Size, MifareBlocks.Size);
        }
        return dump;
    }

    public PortalWriteResult TryWriteFullDump(int slotZeroBased, byte[] desiredDump, PortalWriteTiming? timingOverride = null)
    {
        var timing = timingOverride ?? _timing;

        if (desiredDump.Length != DumpSize)
            throw new ArgumentException($"Dump must be exactly {DumpSize} bytes.", nameof(desiredDump));

        var currentBlock0 = ReadBlock(slotZeroBased, 0);
        if (currentBlock0 is null)
            return new PortalWriteResult(false, "Could not read block 0 for the pre-write safety check.");

        if (!currentBlock0.AsSpan(0, 4).SequenceEqual(desiredDump.AsSpan(0, 4)))
            return new PortalWriteResult(false, "The figure on the portal changed since editing started - write aborted.");

        var stopwatch = Stopwatch.StartNew();

        var pending = Enumerable.Range(0, MifareBlocks.Count).Where(MifareBlocks.IsWritable).ToList();

        // Pass 1: fire every write back-to-back so each block's settle overlaps the writes after it,
        // instead of paying a full settle per block. The last write still needs one settle window.
        foreach (var page in pending)
        {
            WriteBlock(slotZeroBased, page, desiredDump.AsSpan(page * MifareBlocks.Size, MifareBlocks.Size).ToArray());
            SleepIfPositive(timing.WritePacingMilliseconds);
        }
        SleepIfPositive(timing.PostWriteSettleMilliseconds);

        // Passes 2..N: read each pending block back; rewrite only the mismatches, this time with a real
        // per-block settle. Converges in one pass when the batch landed cleanly.
        var verifyPasses = 0;
        var blocksRewritten = 0;
        for (var pass = 0; pass < timing.MaxVerifyPasses && pending.Count > 0; pass++)
        {
            verifyPasses++;
            var stillPending = new List<int>();
            foreach (var page in pending)
            {
                var payload = desiredDump.AsSpan(page * MifareBlocks.Size, MifareBlocks.Size).ToArray();
                var readback = ReadBlock(slotZeroBased, page);
                if (readback is not null && readback.AsSpan().SequenceEqual(payload))
                    continue;

                blocksRewritten++;
                if (WriteBlockWithVerify(slotZeroBased, page, payload, timing))
                    continue;

                if (IsFigureGone(slotZeroBased))
                    return new PortalWriteResult(false, "The figure was taken off before it was completely written.",
                        stopwatch.ElapsedMilliseconds, verifyPasses, blocksRewritten);
                stillPending.Add(page);
            }
            pending = stillPending;
        }

        stopwatch.Stop();

        return pending.Count > 0
            ? new PortalWriteResult(false, $"Write verification failed at page {pending[0]} after {verifyPasses} verify passes.",
                stopwatch.ElapsedMilliseconds, verifyPasses, blocksRewritten)
            : new PortalWriteResult(true, null, stopwatch.ElapsedMilliseconds, verifyPasses, blocksRewritten);
    }

    public void SetColor(byte r, byte g, byte b)
    {
        var report = PortalCommandBuilder.BuildSetColor(r, g, b);
        for (var i = 0; i < HandshakeRepeatCount; i++)
        {
            transport.Write(report);
        }
    }

    private byte[]? ReadBlock(int slotZeroBased, int pageIndex)
    {
        for (var send = 0; send < ReadBlockSendAttempts; send++)
        {
            transport.Write(PortalCommandBuilder.BuildReadBlock(slotZeroBased, pageIndex));
            for (var attempt = 0; attempt < BlockDrainPerSend; attempt++)
            {
                if (!transport.TryRead(out var response, BlockReadTimeoutMs))
                    break; // buffer momentarily drained - resend the request and drain again

                // Skip status reports and other-page replies until this exact slot+page's reply
                // arrives; a figure whose NFC read hasn't settled yet gets no reply, so retry later.
                if (PortalResponseParser.TryParseReadBlock(response, slotZeroBased, pageIndex, out var payload))
                    return payload;
            }
        }
        return null;
    }

    private void WriteBlock(int slotZeroBased, int pageIndex, byte[] payload)
        => transport.Write(PortalCommandBuilder.BuildWriteBlock(slotZeroBased, pageIndex, payload));

    private bool WriteBlockWithVerify(int slotZeroBased, int pageIndex, byte[] payload, PortalWriteTiming timing)
    {
        for (var attempt = 0; attempt < timing.WriteVerifyAttempts; attempt++)
        {
            WriteBlock(slotZeroBased, pageIndex, payload);
            SleepIfPositive(timing.BlockRewriteSettleMilliseconds);

            var readback = ReadBlock(slotZeroBased, pageIndex);
            if (readback is not null && readback.AsSpan().SequenceEqual(payload))
                return true;
        }
        return false;
    }

    private bool IsFigureGone(int slotZeroBased)
    {
        var status = PollStatus();
        return status.State == PortalState.Normal && !PortalSlotResolver.IsPresent(status.PresenceMask, slotZeroBased);
    }

    private static void SleepIfPositive(int milliseconds)
    {
        if (milliseconds > 0)
            Thread.Sleep(milliseconds);
    }

    public void Dispose() => transport.Dispose();
}
