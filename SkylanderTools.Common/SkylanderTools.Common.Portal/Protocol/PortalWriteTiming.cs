namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Tunable timing for <see cref="IPortalProtocolClient.TryWriteFullDump"/>'s pipelined write.
/// Defaults are conservative-but-fast for a wired portal - lower them to speed writes up, raise them if
/// the portal starts dropping writes (a rising <see cref="PortalWriteResult.BlocksRewritten"/> count).</summary>
public sealed record PortalWriteTiming
{
    /// <summary>Delay between consecutive block writes in the batch pass. Paces to just above the portal's
    /// ~22ms command cadence: measured on a wired portal, 35ms is the lowest pacing with zero dropped
    /// writes (and thus the fastest overall, ~2.7s) - below it the NFC engine is overrun and most blocks
    /// fall to the slow per-block rewrite path.</summary>
    public int WritePacingMilliseconds { get; init; } = 35;

    /// <summary>One settle after the final batch write, before the verify pass reads blocks back - only
    /// the last-written block hasn't already had settle time during the writes that followed it.</summary>
    public int PostWriteSettleMilliseconds { get; init; } = 40;

    /// <summary>Per-block settle used only when rewriting a block that failed verification.</summary>
    public int BlockRewriteSettleMilliseconds { get; init; } = 100;

    /// <summary>Write attempts per block in a rewrite before giving up on it that pass.</summary>
    public int WriteVerifyAttempts { get; init; } = 3;

    /// <summary>How many verify+rewrite passes to run before failing the write.</summary>
    public int MaxVerifyPasses { get; init; } = 2;

    /// <summary>The shared default timing.</summary>
    public static PortalWriteTiming Default { get; } = new();
}
