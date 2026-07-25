namespace SkylanderTools.Common.Portal;

/// <summary>The outcome of writing a figure dump back to the portal.</summary>
/// <param name="Success">Whether every non-skipped block was written and verified.</param>
/// <param name="FailureReason">A human-readable reason when <paramref name="Success"/> is false.</param>
/// <param name="ElapsedMilliseconds">Wall-clock time the write pipeline took (0 for early aborts).</param>
/// <param name="VerifyPasses">How many verify+rewrite passes ran.</param>
/// <param name="BlocksRewritten">How many blocks needed a rewrite after the initial batch (0 is ideal).</param>
public sealed record PortalWriteResult(
    bool Success,
    string? FailureReason,
    long ElapsedMilliseconds = 0,
    int VerifyPasses = 0,
    int BlocksRewritten = 0);
