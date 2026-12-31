using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Service.PortalServ;

/// <summary>What is on the slots of an emulated portal, seen as figures on places. A figure is on the slot with the number of its place. The
/// bottom half of a SWAP Force figure has a slot of its own behind those of all places, so that there is room for both halves on every place.</summary>
internal sealed class PortalContents
{
    public const int PlaceCount = 4;

    private readonly IVirtualFigureStore _store;

    /// <param name="figures">What the emulator reports.</param>
    /// <param name="repository">Tells which figures these are.</param>
    /// <param name="store">Knows the files of the app.</param>
    public PortalContents(IReadOnlyList<LoadedFigure> figures, ISkylanderRepository repository, IVirtualFigureStore store)
    {
        _store = store;
        var entries = figures.Select(figure => repository.Identify(figure.CharacterId, figure.Variant)).ToList();
        Chips = [.. figures.Zip(entries, (figure, entry) => new PlacedChip(figure, entry is null ? null : new FigureChip(entry, entries.Count(other => other == entry) == 1 ? FindLoadedFile(entry) : null)))];
        Figures = [.. Enumerable.Range(0, PlaceCount).Select(CreateFigure).Where(figure => figure.Chips.Count > 0)];
    }

    /// <summary>Everything that the emulator reports.</summary>
    public IReadOnlyList<PlacedChip> Chips { get; }

    /// <summary>The figures on the places. Whatever is on further slots doesn't belong to the app.</summary>
    public IReadOnlyList<PlacedFigure> Figures { get; }

    /// <summary>The slot that a chip takes on a place.</summary>
    public static int GetSlot(SkyObjectEntry chip, int place) => IsBottom(chip) ? place + PlaceCount : place;

    public PlacedFigure? Find(int place) => Figures.FirstOrDefault(figure => figure.Place == place);

    /// <summary>The figures with a chip of a kind. There can be more than one if some were loaded from outside of the app.</summary>
    public IReadOnlyList<PlacedFigure> FindWith(SkyObjectEntry entry) => [.. Figures.Where(figure => figure.Chips.Any(chip => chip.Chip?.Entry == entry))];

    /// <summary>The first place with room for a figure, or <see langword="null"/> if there is none.</summary>
    public int? FindFreePlace(IEnumerable<FigureChip> figure)
        => Enumerable.Range(0, PlaceCount)
            .Where(place => Find(place) is null && !figure.Select(chip => GetSlot(chip.Entry, place)).Intersect(Chips.Select(chip => chip.Loaded.Slot)).Any())
            .Cast<int?>()
            .FirstOrDefault();

    private PlacedFigure CreateFigure(int place)
    {
        var main = Chips.FirstOrDefault(chip => chip.Loaded.Slot == place);
        var bottom = Chips.FirstOrDefault(chip => chip.Loaded.Slot == place + PlaceCount && IsBottom(chip.Chip?.Entry));
        var isTopMissing = main is null || main.Chip?.Entry is SkylanderEntry { Half: SwapForceHalf.Top };
        return new PlacedFigure(place, [.. new[] { main, isTopMissing ? bottom : null }.OfType<PlacedChip>()]);
    }

    // Emulators only tell which figure is on a slot, but not its file. If there are two of a kind, one of them has to come from somewhere else.
    private string? FindLoadedFile(SkyObjectEntry entry) => _store.GetChips(entry).Where(_store.IsInUse).ToList() is [var chip] ? chip.File : null;

    private static bool IsBottom(SkyObjectEntry? chip) => chip is SkylanderEntry { Half: SwapForceHalf.Bottom };
}
