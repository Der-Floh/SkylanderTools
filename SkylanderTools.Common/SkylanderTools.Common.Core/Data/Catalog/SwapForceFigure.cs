namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A SWAP Force figure, put together from any top and any bottom. One of them can be missing.</summary>
/// <param name="Top">The top half.</param>
/// <param name="Bottom">The bottom half.</param>
public sealed record SwapForceFigure(SkylanderEntry? Top, SkylanderEntry? Bottom)
{
    /// <summary>The name of the figure, which both halves give a part of: the top of Hoot Loop on the bottom of Free Ranger is Hoot Ranger.
    /// Only the tops have a name of their own for special versions, such as Dark Blast Zone.</summary>
    public string? Name => this is { Top.WholeName: { } top, Bottom.WholeBaseName: { } bottom }
        ? $"{top[..^GetLastWord(top).Length]}{GetLastWord(bottom)}"
        : (Top ?? Bottom)?.DisplayName;

    /// <summary>The element of the top and that of the bottom, if they differ.</summary>
    public IReadOnlyList<SkylanderElement> Elements => [.. new[] { Top?.Element, Bottom?.Element }.OfType<SkylanderElement>().Distinct()];

    /// <summary>The figure of which there is only one half.</summary>
    public static SwapForceFigure From(SkylanderEntry half) => half.Half is SwapForceHalf.Top ? new(half, null) : new(null, half);

    private static string GetLastWord(string name) => name[(name.LastIndexOf(' ') + 1)..];
}
