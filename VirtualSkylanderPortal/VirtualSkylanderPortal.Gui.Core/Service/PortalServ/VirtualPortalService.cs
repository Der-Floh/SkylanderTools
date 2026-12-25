using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Gui.Core.Service.PortalServ;

/// <inheritdoc cref="IVirtualPortalService"/>
/// <summary>Creates the service.</summary>
/// <param name="portalSelector">Finds the portal to use.</param>
/// <param name="figureStore">Provides the files that the portal loads.</param>
/// <param name="repository">Tells which figures are on the portal.</param>
public sealed class VirtualPortalService(
    IVirtualPortalSelector portalSelector,
    IVirtualFigureStore figureStore,
    ISkylanderRepository repository) : IVirtualPortalService
{
    private readonly object _queueLock = new();
    private Task _lastRequest = Task.CompletedTask;

    /// <inheritdoc/>
    public int SlotCount => 4;

    /// <inheritdoc/>
    public Task<PortalState> GetStateAsync() => EnqueueAsync((_, _) => Task.CompletedTask);

    /// <inheritdoc/>
    public Task<PortalState> AddAsync(SkyObjectEntry entry) => EnqueueAsync((portal, figures)
        => figures.Any(figure => IsSame(figure, entry)) ? Task.CompletedTask : AddAsync(portal, figures, entry));

    /// <inheritdoc/>
    public Task<PortalState> PlaceAsync(SkyObjectEntry entry, int slot) => EnqueueAsync(async (portal, figures) =>
    {
        if (figures.Any(figure => figure.Slot == slot && IsSame(figure, entry)))
            return;
        if (figures.Any(figure => IsSame(figure, entry)) && !IsPlacedByApp(entry, figures))
            throw new VirtualPortalException($"{entry.DisplayName} was loaded from another file, so it can only be moved in {portal.Name}.");

        var path = figureStore.GetOrCreateFile(entry);
        await RemoveAsync(portal, figures.Where(figure => figure.Slot == slot || IsSame(figure, entry))).ConfigureAwait(false);
        await portal.PlaceAsync(path, slot).ConfigureAwait(false);
    });

    /// <inheritdoc/>
    public Task<PortalState> ToggleAsync(SkyObjectEntry entry) => EnqueueAsync((portal, figures)
        => figures.Any(figure => IsSame(figure, entry))
            ? RemoveAsync(portal, figures.Where(figure => IsSame(figure, entry)))
            : AddAsync(portal, figures, entry));

    /// <inheritdoc/>
    public Task<PortalState> RemoveAsync(int slot) => EnqueueAsync((portal, figures)
        => RemoveAsync(portal, figures.Where(figure => figure.Slot == slot)));

    /// <inheritdoc/>
    public Task<PortalState> RemoveGameAsync(SkylanderGame game) => EnqueueAsync((portal, figures)
        => RemoveAsync(portal, figures.Where(figure
            => repository.FindEntry(figure.CharacterId, figure.Variant) is { } entry && entry.Game == game && IsPlacedByApp(entry, figures))));

    private Task AddAsync(IVirtualPortal portal, IReadOnlyList<LoadedFigure> figures, SkyObjectEntry entry)
    {
        var freeSlots = Enumerable.Range(0, SlotCount).Except(figures.Select(figure => figure.Slot)).ToList();
        return freeSlots.Count > 0
            ? portal.PlaceAsync(figureStore.GetOrCreateFile(entry), freeSlots[0])
            : throw new VirtualPortalException("Every slot of the portal is taken. Remove a figure first.");
    }

    private static async Task RemoveAsync(IVirtualPortal portal, IEnumerable<LoadedFigure> figures)
    {
        foreach (var figure in figures)
            await portal.RemoveAsync(figure.Slot).ConfigureAwait(false);
    }

    // Portals only tell which figure is on a slot, but not its file. If there are two of a kind, one of them
    // has to come from somewhere else.
    private bool IsPlacedByApp(SkyObjectEntry entry, IReadOnlyList<LoadedFigure> figures)
        => figures.Count(figure => IsSame(figure, entry)) == 1 && figureStore.IsInUse(entry);

    private static bool IsSame(LoadedFigure figure, SkyObjectEntry entry)
        => figure.CharacterId == entry.Id && figure.Variant == entry.VariantNumber;

    private Task<PortalState> EnqueueAsync(Func<IVirtualPortal, IReadOnlyList<LoadedFigure>, Task> request)
    {
        lock (_queueLock)
        {
            var result = RunAfterAsync(_lastRequest, request);
            _lastRequest = result;
            return result;
        }
    }

    private async Task<PortalState> RunAfterAsync(Task previous, Func<IVirtualPortal, IReadOnlyList<LoadedFigure>, Task> request)
    {
        // Whoever made the previous request deals with its failure.
        await Task.WhenAny(previous).ConfigureAwait(false);

        var portal = await portalSelector.SelectAsync().ConfigureAwait(false)
            ?? throw new VirtualPortalException("No virtual portal is available. Is RPCS3 running with its Skylanders portal server enabled?");
        await request(portal, await GetFiguresAsync(portal).ConfigureAwait(false)).ConfigureAwait(false);
        return new PortalState(portal.Name, await GetFiguresAsync(portal).ConfigureAwait(false));
    }

    private async Task<IReadOnlyList<LoadedFigure>> GetFiguresAsync(IVirtualPortal portal)
    {
        var figures = await portal.GetFiguresAsync().ConfigureAwait(false);
        return [.. figures.Where(figure => figure.Slot < SlotCount)];
    }
}
