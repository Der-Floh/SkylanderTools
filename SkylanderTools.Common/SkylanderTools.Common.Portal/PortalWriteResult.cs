namespace SkylanderTools.Common.Portal;

/// <summary>The outcome of writing a figure dump back to the portal.</summary>
/// <param name="Success">Whether the figure holds the whole dump.</param>
/// <param name="FailureReason">A human-readable reason when <paramref name="Success"/> is false.</param>
/// <param name="ElapsedMilliseconds">Wall-clock time of a successful write.</param>
/// <param name="BlocksWritten">How many blocks differed from the figure and were written.</param>
/// <param name="BlocksRewritten">How many of them needed a rewrite after the initial batch (0 is ideal).</param>
public sealed record PortalWriteResult(
    bool Success,
    string? FailureReason,
    long ElapsedMilliseconds = 0,
    int BlocksWritten = 0,
    int BlocksRewritten = 0);
