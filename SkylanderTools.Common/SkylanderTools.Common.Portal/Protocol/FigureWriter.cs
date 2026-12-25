using System.Diagnostics;

using SkylanderTools.Common.Core.Protocol;

namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Writes a dump to the figure on a portal slot. Only touches blocks that differ, and stops as soon
/// as the figure is gone, so that another one never receives its data.</summary>
/// <param name="protocol">Reads and writes single blocks.</param>
/// <param name="slotZeroBased">The zero-based portal slot of the figure.</param>
/// <param name="dump">The dump to write.</param>
/// <param name="timing">How much time the portal gets for the writes.</param>
internal sealed class FigureWriter(PortalProtocolClient protocol, int slotZeroBased, byte[] dump, PortalWriteTiming timing)
{
    private const int WritesPerIdentityCheck = 8;

    private int _blocksWritten;
    private int _blocksRewritten;

    /// <summary>Writes the dump and reads it back.</summary>
    /// <exception cref="PortalIOException">The figure isn't completely written. The message tells why.</exception>
    public PortalWriteResult Write()
    {
        var stopwatch = Stopwatch.StartNew();
        EnsureSameFigure();
        foreach (var stage in MifareBlocks.WriteStages)
            WriteStage(stage);
        return new PortalWriteResult(true, null, stopwatch.ElapsedMilliseconds, _blocksWritten, _blocksRewritten);
    }

    private void WriteStage(IReadOnlyList<int> stage)
    {
        List<int> pending = [.. stage.Where(block => !IsWritten(block))];
        if (pending.Count == 0)
            return;

        _blocksWritten += pending.Count;
        WriteBatch(pending);
        for (var pass = 0; pass < timing.MaxVerifyPasses && pending.Count > 0; pass++)
            pending = [.. pending.Where(block => !IsWritten(block) && !TryRewrite(block))];

        if (pending.Count > 0)
            throw new PortalIOException($"Block {pending[0]} could not be written to the figure.");
    }

    // Each block settles during the writes after it, so only the last one needs extra time.
    private void WriteBatch(IReadOnlyList<int> blocks)
    {
        for (var i = 0; i < blocks.Count; i++)
        {
            if (i % WritesPerIdentityCheck == 0)
                EnsureSameFigure();

            WriteBlock(blocks[i]);
            Wait(timing.WritePacingMilliseconds);
        }
        Wait(timing.PostWriteSettleMilliseconds);
    }

    private bool TryRewrite(int block)
    {
        _blocksRewritten++;
        for (var attempt = 0; attempt < timing.WriteVerifyAttempts; attempt++)
        {
            EnsureSameFigure();
            WriteBlock(block);
            Wait(timing.BlockRewriteSettleMilliseconds);
            if (IsWritten(block))
                return true;
        }
        return false;
    }

    private bool IsWritten(int block)
    {
        if (ReadBlock(block) is { } content)
            return content.SequenceEqual(GetContent(block));

        EnsureSameFigure();
        return false;
    }

    private void EnsureSameFigure()
    {
        var identity = ReadBlock(MifareBlocks.Identity)
            ?? throw new PortalIOException("The figure on the portal can't be read right now.");
        if (!identity.SequenceEqual(GetContent(MifareBlocks.Identity)))
            throw new PortalIOException("The figure on the portal changed, so it wasn't saved.");
    }

    private byte[]? ReadBlock(int block)
    {
        var content = protocol.ReadBlock(slotZeroBased, block);
        if (content is null && protocol.IsFigureGone(slotZeroBased))
            throw new PortalIOException("The figure was taken off before it was completely written.");
        return content;
    }

    private void WriteBlock(int block) => protocol.WriteBlock(slotZeroBased, block, GetContent(block));

    private byte[] GetContent(int block) => dump.AsSpan(block * MifareBlocks.Size, MifareBlocks.Size).ToArray();

    private static void Wait(int milliseconds)
    {
        if (milliseconds > 0)
            Thread.Sleep(milliseconds);
    }
}
