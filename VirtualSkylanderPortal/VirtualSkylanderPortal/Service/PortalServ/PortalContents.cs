using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.Service.PortalServ;

/// <summary>What is on the slots of an emulated portal, seen as figures on places. A figure is on the slot with the number of its place. The
/// bottom half of a SWAP Force figure has a slot of its own behind those of all places, so that there is room for both halves on every place.</summary>
/// <param name="chips">What the emulator reports.</param>
/// <param name="repository">Tells which of them are halves.</param>
internal sealed class PortalContents(IReadOnlyList<LoadedFigure> chips, ISkylanderRepository repository)
{
    public const int PlaceCount = 4;

    /// <summary>Everything that the emulator reports.</summary>
    public IReadOnlyList<LoadedFigure> Chips => chips;

    /// <summary>The figures on the places. Whatever is on further slots doesn't belong to the app.</summary>
    public IReadOnlyList<PlacedFigure> Figures { get; } =
        [.. Enumerable.Range(0, PlaceCount).Select(place => CreateFigure(place, chips, repository)).Where(figure => figure.Chips.Count > 0)];

    /// <summary>The slot that a chip takes on a place.</summary>
    public static int GetSlot(SkyObjectEntry chip, int place) => IsBottom(chip) ? place + PlaceCount : place;

    public static bool IsSame(LoadedFigure chip, SkyObjectEntry entry) => chip.CharacterId == entry.Id && chip.Variant == entry.VariantNumber;

    public PlacedFigure? Find(int place) => Figures.FirstOrDefault(figure => figure.Place == place);

    /// <summary>The figures that a chip is a part of. There can be more than one if some were loaded from other files.</summary>
    public IReadOnlyList<PlacedFigure> FindWith(SkyObjectEntry chip) => [.. Figures.Where(figure => figure.Chips.Any(other => IsSame(other, chip)))];

    /// <summary>The first place with room for a figure, or <see langword="null"/> if there is none.</summary>
    public int? FindFreePlace(IEnumerable<SkyObjectEntry> figure)
        => Enumerable.Range(0, PlaceCount)
            .Where(place => Find(place) is null && !figure.Select(chip => GetSlot(chip, place)).Intersect(chips.Select(chip => chip.Slot)).Any())
            .Cast<int?>()
            .FirstOrDefault();

    private static PlacedFigure CreateFigure(int place, IReadOnlyList<LoadedFigure> chips, ISkylanderRepository repository)
    {
        var main = chips.FirstOrDefault(chip => chip.Slot == place);
        var bottom = chips.FirstOrDefault(chip => chip.Slot == place + PlaceCount && IsBottom(Describe(chip)));
        var isTopMissing = main is null || Describe(main) is SkylanderEntry { Half: SwapForceHalf.Top };
        return new PlacedFigure(place, [.. new[] { main, isTopMissing ? bottom : null }.OfType<LoadedFigure>()]);

        SkyObjectEntry? Describe(LoadedFigure chip) => repository.FindEntry(chip.CharacterId, chip.Variant);
    }

    private static bool IsBottom(SkyObjectEntry? chip) => chip is SkylanderEntry { Half: SwapForceHalf.Bottom };
}
