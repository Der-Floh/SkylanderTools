using SkylanderTools.Common.Core.Protocol;

namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Which physical pages a figure write must never touch (identity/key sector and trailers).</summary>
internal static class PortalBlockSkipPolicy
{
    /// <summary>Whether the page at <paramref name="pageIndex"/> must be skipped when writing a figure.</summary>
    public static bool ShouldSkipWrite(int pageIndex) => MifareBlockSkipPolicy.ShouldSkip(pageIndex);
}
