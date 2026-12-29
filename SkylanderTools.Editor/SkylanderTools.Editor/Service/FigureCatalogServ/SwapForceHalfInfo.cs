using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>What the editor shows about a half of a SWAP Force figure.</summary>
/// <param name="Half">Which half it is.</param>
/// <param name="Name">The name of the figure that it belongs to.</param>
/// <param name="Picture">The name of the picture of the half.</param>
/// <param name="Element">The element of the half.</param>
/// <param name="ElementSymbol">The path of the element's symbol.</param>
/// <param name="SwapSkill">What a bottom can do in SWAP Zones, or <see langword="null"/> for a top.</param>
public sealed record SwapForceHalfInfo(SwapForceHalf Half, string Name, string Picture, string Element, string? ElementSymbol, string? SwapSkill)
{
    public string Label => $"{Half} half";

    public bool IsBottom => Half is SwapForceHalf.Bottom;
}
