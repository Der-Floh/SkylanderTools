using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Service.PortalServ;

/// <summary>A figure on the portal.</summary>
/// <param name="Place">The zero-based place that the app shows it on.</param>
/// <param name="Chips">What the emulator calls figures: one, or the halves of a SWAP Force figure that are there, starting with the top.</param>
public sealed record PlacedFigure(int Place, IReadOnlyList<PlacedChip> Chips)
{
    /// <summary>Whether all of it was loaded from the files of the app.</summary>
    public bool IsFromApp => Chips.All(chip => chip.IsFromApp);

    /// <summary>Whether a chip can be a part of the figure.</summary>
    public bool Contains(FigureChip chip) => Chips.Any(other => other.Chip?.Matches(chip) == true);
}

/// <summary>A chip on the portal.</summary>
/// <param name="Loaded">What the emulator reports.</param>
/// <param name="Chip">What the app knows about it, or <see langword="null"/> if the figure is unknown.</param>
public sealed record PlacedChip(LoadedFigure Loaded, FigureChip? Chip)
{
    /// <summary>Whether it was loaded from the files of the app.</summary>
    public bool IsFromApp => Chip?.File is not null;
}
