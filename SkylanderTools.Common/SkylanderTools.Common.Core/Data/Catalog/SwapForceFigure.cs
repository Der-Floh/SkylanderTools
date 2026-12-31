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

    /// <summary>The halves that are there, starting with the top.</summary>
    public IReadOnlyList<SkylanderEntry> Halves => [.. new[] { Top, Bottom }.OfType<SkylanderEntry>()];

    /// <summary>The element of the top and that of the bottom, if they differ.</summary>
    public IReadOnlyList<SkylanderElement> Elements => [.. Halves.Select(half => half.Element).OfType<SkylanderElement>().Distinct()];

    /// <summary>The figure that some halves make up, or one of them alone.</summary>
    public static SwapForceFigure From(params IEnumerable<SkylanderEntry> halves) => halves.Aggregate(new SwapForceFigure(null, null), (figure, half) => figure.With(half));

    /// <summary>The figure with another half.</summary>
    public SwapForceFigure With(SkylanderEntry half) => half.Half is SwapForceHalf.Top ? this with { Top = half } : this with { Bottom = half };

    private static string GetLastWord(string name) => name[(name.LastIndexOf(' ') + 1)..];
}
