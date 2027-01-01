using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureContentServ;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <summary>What the app shows of a figure.</summary>
/// <param name="Entry">The figure's catalog entry, or that of a half of a SWAP Force figure. <see langword="null"/> for an unknown figure.</param>
/// <param name="Name">The name shown to the user. A Creation Crystal with an Imaginator is named after it.</param>
/// <param name="Picture">The name of the figure's picture.</param>
/// <param name="Version">Which version of the character it is, or <see langword="null"/> if it is the plain one or if the name tells it already.</param>
/// <param name="Details">What else neither the name nor the picture tells, or <see langword="null"/> if there is nothing to add.</param>
/// <param name="SwapForce">The halves of a SWAP Force figure, or <see langword="null"/> for all other figures.</param>
/// <param name="Progress">What the file of the figure tells, or <see langword="null"/> if it was never used or if its file isn't known.</param>
public sealed record FigureItem(
    SkyObjectEntry? Entry,
    string Name,
    string Picture,
    string? Version = null,
    string? Details = null,
    SwapForceFigure? SwapForce = null,
    FigureProgress? Progress = null)
{
    /// <summary>Who is inside the figure, or <see langword="null"/> if nobody is or if it isn't known.</summary>
    public FigureContent? Content => Progress?.Content;

    /// <summary>The level as text, or <see langword="null"/> if the figure has none of its own or was never used.</summary>
    public string? Level => Progress?.Level is { } level ? $"Level {level}" : null;

    /// <summary>What to show below the name, or <see langword="null"/> if there is nothing to add to it.</summary>
    public string? Subtitle => new[] { Version, Details, Level }.OfType<string>().ToList() is { Count: > 0 } parts ? string.Join(" · ", parts) : null;

    /// <summary>The catalog entries of everything the figure consists of, starting with the top half of a SWAP Force figure.</summary>
    public IReadOnlyList<SkyObjectEntry> Chips => SwapForce is not null ? SwapForce.Halves : Entry is null ? [] : [Entry];
}

/// <summary>A character together with all of its variants, of which the user picks one.</summary>
/// <param name="Variants">The variants, in the order of their variant ids.</param>
/// <param name="DefaultVariant">The variant that is shown first.</param>
public sealed record FigureGroup(IReadOnlyList<FigureItem> Variants, FigureItem DefaultVariant);
