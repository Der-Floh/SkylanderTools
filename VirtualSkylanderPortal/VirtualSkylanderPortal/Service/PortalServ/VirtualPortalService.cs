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
    public Task<PortalState> AddAsync(params IReadOnlyList<SkyObjectEntry> chips) => EnqueueAsync((portal, contents)
        => chips.Any(chip => contents.FindWith(chip).Count > 0) ? Task.CompletedTask : AddAsync(portal, contents, chips));

    /// <inheritdoc/>
    public Task<PortalState> PlaceAsync(int place, params IReadOnlyList<SkyObjectEntry> chips) => EnqueueAsync(async (portal, contents) =>
    {
        if (contents.Find(place) is { } current && current.Chips.Count == chips.Count && current.Chips.Zip(chips, PortalContents.IsSame).All(isSame => isSame))
            return;

        var users = chips.SelectMany(contents.FindWith).ToList();
        EnsureOwnFiles(portal, contents, users);
        PrepareFiles(chips);
        await RemoveAsync(portal, contents.Figures.Where(figure => figure.Place == place || users.Contains(figure))).ConfigureAwait(false);
        await LoadAsync(portal, chips, place).ConfigureAwait(false);
    });

    /// <inheritdoc/>
    public Task<PortalState> ToggleAsync(params IReadOnlyList<SkyObjectEntry> chips) => EnqueueAsync((portal, contents)
        => chips.Select(contents.FindWith).FirstOrDefault(figures => figures.Count > 0) is { } figures
            ? RemoveAsync(portal, figures)
            : AddAsync(portal, contents, chips));

    /// <inheritdoc/>
    public Task<PortalState> SwapAsync(int place, SkylanderEntry half) => EnqueueAsync(async (portal, contents) =>
    {
        var figure = contents.Find(place) ?? throw new VirtualPortalException("The figure is no longer on the portal.");
        if (figure.Chips.Any(chip => PortalContents.IsSame(chip, half)))
            return;

        var users = contents.FindWith(half);
        EnsureOwnFiles(portal, contents, [figure, .. users]);
        PrepareFiles([half]);

        // For the same reason as with PairingTime, there must never be two figures that lack a half.
        await RemoveAsync(portal, users).ConfigureAwait(false);
        var oldHalf = figure.Chips.Select(Describe).OfType<SkylanderEntry>().FirstOrDefault(chip => chip.Half == half.Half);
        if (oldHalf is not null)
            await portal.RemoveAsync(PortalContents.GetSlot(oldHalf, place)).ConfigureAwait(false);
        await LoadAsync(portal, [half], place).ConfigureAwait(false);
        if (oldHalf is null)
            return;

        foreach (var user in users)
        {
            var otherHalves = user.Chips.Where(chip => !PortalContents.IsSame(chip, half)).Select(Describe).OfType<SkyObjectEntry>();
            await LoadAsync(portal, [.. otherHalves, oldHalf], user.Place).ConfigureAwait(false);
        }
    });

    /// <inheritdoc/>
    public Task<PortalState> RemoveAsync(int place) => EnqueueAsync((portal, contents)
        => RemoveAsync(portal, contents.Figures.Where(figure => figure.Place == place)));

    /// <inheritdoc/>
    public Task<PortalState> RemoveGamesAsync(IReadOnlyCollection<SkylanderGame> games) => EnqueueAsync((portal, contents)
        => RemoveAsync(portal, contents.Chips.Where(chip => Describe(chip)?.Game is { } game && games.Contains(game) && IsPlacedByApp(chip, contents))));

    private Task AddAsync(IVirtualPortal portal, PortalContents contents, IReadOnlyList<SkyObjectEntry> chips)
        => contents.FindFreePlace(chips) is { } place
            ? LoadAsync(portal, chips, place)
            : throw new VirtualPortalException("Every place on the portal is taken. Take a figure off first.");

    private async Task LoadAsync(IVirtualPortal portal, IReadOnlyList<SkyObjectEntry> chips, int place)
    {
        var isSwapForceFigure = chips.Any(chip => chip is SkylanderEntry { Half: not null });
        if (isSwapForceFigure && _lastSwapForceFigure.Place != place && PairingTime - Stopwatch.GetElapsedTime(_lastSwapForceFigure.Timestamp) is { Ticks: > 0 } remaining)
            await Task.Delay(remaining).ConfigureAwait(false);

        foreach (var chip in chips)
            await portal.PlaceAsync(figureStore.GetOrCreateFile(chip), PortalContents.GetSlot(chip, place)).ConfigureAwait(false);
        if (isSwapForceFigure)
            _lastSwapForceFigure = (place, Stopwatch.GetTimestamp());
    }

    private static Task RemoveAsync(IVirtualPortal portal, IEnumerable<PlacedFigure> figures) => RemoveAsync(portal, figures.SelectMany(figure => figure.Chips));

    private static async Task RemoveAsync(IVirtualPortal portal, IEnumerable<LoadedFigure> chips)
    {
        foreach (var chip in chips)
            await portal.RemoveAsync(chip.Slot).ConfigureAwait(false);
    }

    // A file that can't be created must not cost the figures that are taken off for it.
    private void PrepareFiles(IEnumerable<SkyObjectEntry> chips)
    {
        foreach (var chip in chips)
            figureStore.GetOrCreateFile(chip);
    }

    private void EnsureOwnFiles(IVirtualPortal portal, PortalContents contents, IEnumerable<PlacedFigure> figures)
    {
        if (figures.SelectMany(figure => figure.Chips).FirstOrDefault(chip => !IsPlacedByApp(chip, contents)) is { } foreign)
            throw new VirtualPortalException($"{Describe(foreign)?.DisplayName ?? "The figure"} was loaded from another file, so it can only be moved in {portal.Name}.");
    }

    // Portals only tell which figure is on a slot, but not its file. If there are two of a kind, one of them has to come from somewhere else.
    private bool IsPlacedByApp(LoadedFigure chip, PortalContents contents)
        => Describe(chip) is { } entry && contents.Chips.Count(other => PortalContents.IsSame(other, entry)) == 1 && figureStore.IsInUse(entry);

    private SkyObjectEntry? Describe(LoadedFigure chip) => repository.FindEntry(chip.CharacterId, chip.Variant);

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
        var contents = await GetContentsAsync(portal).ConfigureAwait(false);
        return new PortalState(portal.Name, [.. contents.Figures.Select(figure => figure with { IsFromApp = figure.Chips.All(chip => IsPlacedByApp(chip, contents)) })]);
    }

    private async Task<PortalContents> GetContentsAsync(IVirtualPortal portal) => new(await portal.GetFiguresAsync().ConfigureAwait(false), repository);
}
