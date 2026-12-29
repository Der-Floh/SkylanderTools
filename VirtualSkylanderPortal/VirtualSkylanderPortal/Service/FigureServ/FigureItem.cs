using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <summary>What the app shows of a figure.</summary>
/// <param name="Entry">The figure's catalog entry, or that of a half of a SWAP Force figure. <see langword="null"/> for an unknown figure.</param>
/// <param name="Name">The name shown to the user.</param>
/// <param name="Picture">The name of the figure's picture.</param>
/// <param name="SwapForce">The halves of a SWAP Force figure, or <see langword="null"/> for all other figures.</param>
public sealed record FigureItem(SkyObjectEntry? Entry, string Name, string Picture, SwapForceFigure? SwapForce = null)
{
    /// <summary>The catalog entries of everything the figure consists of, starting with the top half of a SWAP Force figure.</summary>
    public IReadOnlyList<SkyObjectEntry> Chips => SwapForce is not null ? SwapForce.Halves : Entry is null ? [] : [Entry];
}

/// <summary>A character together with all of its variants, of which the user picks one.</summary>
/// <param name="Variants">The variants, in the order of their variant ids.</param>
/// <param name="DefaultVariant">The variant that is shown first.</param>
public sealed record FigureGroup(IReadOnlyList<FigureItem> Variants, FigureItem DefaultVariant);
