using System.Diagnostics;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Service.PortalServ;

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
    private (int Place, long Timestamp) _lastSwapForceFigure = (-1, 0);

    /// <summary>How long a game gets to put the halves of a SWAP Force figure together before those of the next one follow. It can't know which halves
    /// belong together, so it would mix them up if they all came at once.</summary>
    public TimeSpan PairingTime { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <inheritdoc/>
    public int PlaceCount => PortalContents.PlaceCount;

    /// <inheritdoc/>
    public Task<PortalState> GetStateAsync() => EnqueueAsync((_, _) => Task.CompletedTask);

    /// <inheritdoc/>
    public Task<PortalState> AddAsync(params IReadOnlyList<FigureChip> chips) => EnqueueAsync((portal, contents)
        => chips.Any(chip => contents.FindWith(chip.Entry).Count > 0) ? Task.CompletedTask : AddAsync(portal, contents, chips));

    /// <inheritdoc/>
    public Task<PortalState> PlaceAsync(int place, params IReadOnlyList<FigureChip> chips) => EnqueueAsync((portal, contents) => PlaceAsync(portal, contents, place, chips));

    /// <inheritdoc/>
    public Task<PortalState> ToggleAsync(params IReadOnlyList<FigureChip> chips) => EnqueueAsync((portal, contents) =>
    {
        if (chips.FirstOrDefault(chip => contents.FindWith(chip.Entry).Count > 0) is not { } placedChip)
            return AddAsync(portal, contents, chips);

        var figures = contents.FindWith(placedChip.Entry);
        return figures.Any(figure => figure.Contains(placedChip)) ? RemoveAsync(portal, figures) : PlaceAsync(portal, contents, figures[0].Place, chips);
    });

    /// <inheritdoc/>
    public Task<PortalState> SwapAsync(int place, FigureChip half) => EnqueueAsync(async (portal, contents) =>
    {
        var figure = contents.Find(place) ?? throw new VirtualPortalException("The figure is no longer on the portal.");
        if (figure.Contains(half))
            return;

        var users = contents.FindWith(half.Entry).Where(user => user.Place != place).ToList();
        EnsureFromApp(portal, [figure, .. users]);
        figureStore.Prepare(half);

        // For the same reason as with PairingTime, there must never be two figures that lack a half.
        await RemoveAsync(portal, users).ConfigureAwait(false);
        var oldHalf = figure.Chips.Select(chip => chip.Chip!).FirstOrDefault(chip => GetHalf(chip) == GetHalf(half));
        if (oldHalf is not null)
            await portal.RemoveAsync(PortalContents.GetSlot(oldHalf.Entry, place)).ConfigureAwait(false);
        await LoadAsync(portal, [half], place).ConfigureAwait(false);
        if (oldHalf is null)
            return;

        foreach (var user in users)
            await LoadAsync(portal, [.. user.Chips.Select(chip => chip.Chip!).Where(chip => chip.Entry != half.Entry), oldHalf], user.Place).ConfigureAwait(false);
    });

    /// <inheritdoc/>
    public Task<PortalState> RemoveAsync(int place) => EnqueueAsync((portal, contents)
        => RemoveAsync(portal, contents.Figures.Where(figure => figure.Place == place)));

    /// <inheritdoc/>
    public Task<PortalState> RemoveGamesAsync(IReadOnlyCollection<SkylanderGame> games) => EnqueueAsync((portal, contents)
        => RemoveAsync(portal, contents.Chips.Where(chip => chip.IsFromApp && chip.Chip!.Entry.Game is { } game && games.Contains(game))));

    private static SwapForceHalf? GetHalf(FigureChip chip) => (chip.Entry as SkylanderEntry)?.Half;

    private async Task PlaceAsync(IVirtualPortal portal, PortalContents contents, int place, IReadOnlyList<FigureChip> chips)
    {
        if (contents.Find(place) is { } current && current.Chips.Count == chips.Count && chips.All(current.Contains))
            return;

        var users = chips.SelectMany(chip => contents.FindWith(chip.Entry)).ToList();
        EnsureFromApp(portal, users);

        // A file that can't be created must not cost the figures that are taken off for it.
        foreach (var chip in chips)
            figureStore.Prepare(chip);
        await RemoveAsync(portal, contents.Figures.Where(figure => figure.Place == place || users.Contains(figure))).ConfigureAwait(false);
        await LoadAsync(portal, chips, place).ConfigureAwait(false);
    }

    private Task AddAsync(IVirtualPortal portal, PortalContents contents, IReadOnlyList<FigureChip> chips)
        => contents.FindFreePlace(chips) is { } place
            ? LoadAsync(portal, chips, place)
            : throw new VirtualPortalException("Every place on the portal is taken. Take a figure off first.");

    private async Task LoadAsync(IVirtualPortal portal, IReadOnlyList<FigureChip> chips, int place)
    {
        var isSwapForceFigure = chips.Any(chip => GetHalf(chip) is not null);
        if (isSwapForceFigure && _lastSwapForceFigure.Place != place && PairingTime - Stopwatch.GetElapsedTime(_lastSwapForceFigure.Timestamp) is { Ticks: > 0 } remaining)
            await Task.Delay(remaining).ConfigureAwait(false);

        foreach (var chip in chips)
            await portal.PlaceAsync(figureStore.Prepare(chip), PortalContents.GetSlot(chip.Entry, place)).ConfigureAwait(false);
        if (isSwapForceFigure)
            _lastSwapForceFigure = (place, Stopwatch.GetTimestamp());
    }

    private static Task RemoveAsync(IVirtualPortal portal, IEnumerable<PlacedFigure> figures) => RemoveAsync(portal, figures.SelectMany(figure => figure.Chips));

    private static async Task RemoveAsync(IVirtualPortal portal, IEnumerable<PlacedChip> chips)
    {
        foreach (var chip in chips)
            await portal.RemoveAsync(chip.Loaded.Slot).ConfigureAwait(false);
    }

    private static void EnsureFromApp(IVirtualPortal portal, IEnumerable<PlacedFigure> figures)
    {
        if (figures.SelectMany(figure => figure.Chips).FirstOrDefault(chip => !chip.IsFromApp) is { } foreign)
            throw new VirtualPortalException($"{foreign.Chip?.Entry.DisplayName ?? "The figure"} was loaded from another file, so it can only be moved in {portal.Name}.");
    }

    private Task<PortalState> EnqueueAsync(Func<IVirtualPortal, PortalContents, Task> request)
    {
        lock (_queueLock)
        {
            var result = RunAfterAsync(_lastRequest, request);
            _lastRequest = result;
            return result;
        }
    }

    private async Task<PortalState> RunAfterAsync(Task previous, Func<IVirtualPortal, PortalContents, Task> request)
    {
        // Whoever made the previous request deals with its failure.
        await Task.WhenAny(previous).ConfigureAwait(false);

        var portal = await portalSelector.SelectAsync().ConfigureAwait(false)
            ?? throw new VirtualPortalException("No virtual portal is available. Is RPCS3 running with its Skylanders portal server enabled?");
        await request(portal, await GetContentsAsync(portal).ConfigureAwait(false)).ConfigureAwait(false);
        return new PortalState(portal.Name, (await GetContentsAsync(portal).ConfigureAwait(false)).Figures);
    }

    private async Task<PortalContents> GetContentsAsync(IVirtualPortal portal) => new(await portal.GetFiguresAsync().ConfigureAwait(false), repository, figureStore);
}
