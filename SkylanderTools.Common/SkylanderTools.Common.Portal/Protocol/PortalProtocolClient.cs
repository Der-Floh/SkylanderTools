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

    // A reply usually is the next report or the one after it. The portal drops requests now and then, so after a few reports without a
    // reply it is asked again.
    private const int BlockReadTimeoutMs = 60;
    private const int ReportsPerRequest = 6;
    private const int RequestsPerBlock = 16;

    // A figure that was just put on the portal needs a moment until it can be read. Checking for that must not hold up the other figures.
    private const int RequestsPerCheck = 3;

    private const int HeaderBlockCount = 2;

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
        var latest = new PortalStatus(PortalState.Unknown, default);
        for (var attempt = 0; attempt < StatusDrainMaxReads; attempt++)
        {
            if (!transport.TryRead(out var response, StatusDrainTimeoutMs))
                break; // buffer momentarily empty -> we've caught up to the live stream

            var status = PortalResponseParser.ParseStatus(response);
            if (status.State == PortalState.Unknown)
                continue;

            latest = status with { Presence = status.Presence.WithChangesOf(latest.Presence) };
        }
        return latest;
    }

    public byte[]? ReadIdentity(int slotZeroBased) => ReadBlock(slotZeroBased, MifareBlocks.Identity, RequestsPerCheck);

    public byte[]? ReadHeader(int slotZeroBased)
    {
        List<byte> header = [];
        for (var page = 0; page < HeaderBlockCount; page++)
        {
            if (ReadBlock(slotZeroBased, page, RequestsPerCheck) is not { } block)
                return null;
            header.AddRange(block);
        }
        return [.. header];
    }

    public byte[] ReadDump(int slotZeroBased, byte[] header)
    {
        var dump = new byte[DumpSize];
        header.CopyTo(dump, 0);
        for (var page = HeaderBlockCount; page < MifareBlocks.Count; page++)
        {
            var block = ReadBlock(slotZeroBased, page)
                ?? throw new PortalIOException($"Failed to read page {page} from the portal.");
            block.CopyTo(dump, page * MifareBlocks.Size);
        }

        // Without this check, a figure that was swapped in the meantime would leave a mix of both.
        if (ReadBlock(slotZeroBased, MifareBlocks.Identity) is not { } identity || !header.AsSpan(0, MifareBlocks.Size).SequenceEqual(identity))
            throw new PortalIOException("The figure changed while it was read.");
        return dump;
    }

    public PortalWriteResult WriteDump(int slotZeroBased, byte[] dump, PortalWriteTiming? timingOverride = null)
    {
        if (dump.Length != DumpSize)
            throw new ArgumentException($"Dump must be exactly {DumpSize} bytes.", nameof(dump));

        return new FigureWriter(this, slotZeroBased, dump, timingOverride ?? _timing).Write();
    }

    public void SetColor(byte r, byte g, byte b)
    {
        var report = PortalCommandBuilder.BuildSetColor(r, g, b);
        for (var i = 0; i < HandshakeRepeatCount; i++)
        {
            transport.Write(report);
        }
    }

    /// <summary>Reads one block, or returns null if the figure can't be read right now.</summary>
    public byte[]? ReadBlock(int slotZeroBased, int pageIndex, int requests = RequestsPerBlock)
    {
        for (var request = 0; request < requests; request++)
        {
            transport.Write(PortalCommandBuilder.BuildReadBlock(slotZeroBased, pageIndex));
            for (var report = 0; report < ReportsPerRequest; report++)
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

    /// <summary>Sends one block without waiting until it is stored.</summary>
    public void WriteBlock(int slotZeroBased, int pageIndex, byte[] payload)
        => transport.Write(PortalCommandBuilder.BuildWriteBlock(slotZeroBased, pageIndex, payload));

    /// <summary>Whether the portal reports the slot as empty.</summary>
    public bool IsFigureGone(int slotZeroBased)
    {
        var status = PollStatus();
        return status.State == PortalState.Normal && !status.Presence.IsPresent(slotZeroBased);
    }

    public void Dispose() => transport.Dispose();
}
