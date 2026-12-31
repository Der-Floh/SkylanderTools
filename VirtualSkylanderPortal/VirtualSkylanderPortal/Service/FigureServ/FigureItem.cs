using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <summary>What the app shows of a figure.</summary>
/// <param name="Chip">The figure, or a half of a SWAP Force figure. <see langword="null"/> for an unknown figure.</param>
/// <param name="Name">The name shown to the user. A Creation Crystal with an Imaginator is named after it.</param>
/// <param name="Picture">The name of the figure's picture.</param>
/// <param name="Version">Which version of the character it is, or <see langword="null"/> if it is the plain one or if the name tells it already.</param>
/// <param name="Label">What tells the figure apart from others of the same kind, or <see langword="null"/> if there are none.</param>
/// <param name="Details">What else neither the name nor the picture tells, or <see langword="null"/> if there is nothing to add.</param>
/// <param name="OtherHalf">The other half of a SWAP Force figure, or <see langword="null"/> if it is missing and for all other figures.</param>
/// <param name="Progress">What the file of the figure tells, or <see langword="null"/> if it was never used or if its file isn't known.</param>
public sealed record FigureItem(
    FigureChip? Chip,
    string Name,
    string Picture,
    string? Version = null,
    string? Label = null,
    string? Details = null,
    FigureChip? OtherHalf = null,
    FigureProgress? Progress = null)
{
    /// <summary>The figure's catalog entry, or that of a half of a SWAP Force figure. <see langword="null"/> for an unknown figure.</summary>
    public SkyObjectEntry? Entry => Chip?.Entry;

    /// <summary>The halves of a SWAP Force figure, or <see langword="null"/> for all other figures.</summary>
    public SwapForceFigure? SwapForce => Entry is SkylanderEntry { Half: not null } ? SwapForceFigure.From(Chips.Select(chip => chip.Entry).OfType<SkylanderEntry>()) : null;

    /// <summary>Everything that the figure consists of, starting with the top half of a SWAP Force figure.</summary>
    public IReadOnlyList<FigureChip> Chips => [.. new[] { Chip, OtherHalf }.OfType<FigureChip>().OrderBy(chip => chip.Entry is SkylanderEntry { Half: SwapForceHalf.Bottom })];

    /// <summary>Who is inside the figure, or <see langword="null"/> if nobody is or if it isn't known.</summary>
    public FigureContent? Content => Progress?.Content;

    /// <summary>The level as text, or <see langword="null"/> if the figure has none of its own or was never used.</summary>
    public string? Level => Progress?.Level is { } level ? $"Level {level}" : null;

    /// <summary>What to show below the name, or <see langword="null"/> if there is nothing to add to it.</summary>
    public string? Subtitle => Join(" · ", Details, Join(" ", Version, Label), Level);

    /// <summary>Puts texts together, leaving out those that are missing.</summary>
    /// <returns>The text, or <see langword="null"/> if all of them are missing.</returns>
    public static string? Join(string separator, params IEnumerable<string?> texts)
        => string.Join(separator, texts.Where(text => text is not null)) is { Length: > 0 } text ? text : null;
}

/// <summary>A character together with all of its variants, of which the user picks one.</summary>
/// <param name="Variants">The variants, in the order of their variant ids. A variant is there once for each of its files.</param>
/// <param name="DefaultVariant">The variant that is shown first.</param>
public sealed record FigureGroup(IReadOnlyList<FigureItem> Variants, FigureItem DefaultVariant);
