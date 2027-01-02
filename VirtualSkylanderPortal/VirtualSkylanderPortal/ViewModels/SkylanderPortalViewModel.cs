using Avalonia.Controls.Notifications;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The portal panel. It always shows what the emulator reports, never what the app assumes.</summary>
public sealed partial class SkylanderPortalViewModel : ViewModelBase, IFigureTarget
{
    private readonly IVirtualPortalService _portalService;
    private readonly IFigureService _figureService;
    private readonly IFigureContentService _contentService;
    private readonly ISettingsService _settingsService;
    private bool _isExplainingBackgroundInput;
    private bool _isSuspended;
    private IReadOnlyList<(int Place, IReadOnlyList<FigureChip> Chips)> _suspendedFigures = [];

    /// <summary>Raised when other figures are on the portal than before.</summary>
    public event Action? FiguresChanged;

    /// <summary>Raised when the user wants to edit a figure.</summary>
    public event Action<FigureItem>? EditRequested;

    /// <summary>The places on the portal.</summary>
    public IReadOnlyList<PortalPlaceViewModel> Places { get; }

    /// <summary>The name of the emulator that the app is connected to, or <see langword="null"/> if there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected), nameof(ConnectionText), nameof(StatusText))]
    public partial string? PortalName { get; private set; }

    /// <summary>Whether the app looked for an emulator and found none.</summary>
    [ObservableProperty]
    public partial bool IsOffline { get; private set; }

    /// <summary>The half that the user is picking another one for, or <see langword="null"/> if there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSwapping))]
    [NotifyCanExecuteChangedFor(nameof(CancelSwapCommand))]
    public partial HalfSwapViewModel? Swap { get; private set; }

    public bool IsConnected => PortalName is not null;

    public string ConnectionText => IsConnected ? $"{PortalName} connected" : "Not connected";

    public string StatusText => IsConnected ? $"Connected to {PortalName}" : "Looking for RPCS3…";

    /// <summary>How many places are taken, as text.</summary>
    public string Summary => $"{Places.Count(place => place.IsOccupied)} of {Places.Count}";

    /// <summary>Whether there is a SWAP Force figure on the portal, the halves of which can be swapped.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HintText))]
    public partial bool HasSwapForceFigure { get; private set; }

    public string HintText => HasSwapForceFigure
        ? "Click the top or the bottom of a SWAP Force figure on the portal to swap that half, or drag another SWAP Force figure onto it."
        : "Click a figure to put it on the portal and click it again to take it off. You can also drag it onto a place.";

    public bool IsSwapping => Swap is not null;

    /// <inheritdoc/>
    public bool CanDragFigures => true;

    /// <inheritdoc/>
    public bool CanEditFigures => true;

    /// <summary>Creates the panel.</summary>
    public SkylanderPortalViewModel(
        IVirtualPortalService portalService,
        IFigureService figureService,
        IFigureContentService contentService,
        ISettingsService settingsService,
        INotificationService notificationService,
        ILogger<SkylanderPortalViewModel> logger) : base(notificationService, logger)
    {
        _portalService = portalService;
        _figureService = figureService;
        _contentService = contentService;
        _settingsService = settingsService;
        Places = [.. Enumerable.Range(0, portalService.PlaceCount).Select(index => new PortalPlaceViewModel(index, RemoveAsync, ToggleSwap, Edit))];
    }

    /// <summary>Whether any part of a figure is on the portal.</summary>
    public bool Contains(FigureItem figure) => Places.Any(place => HasAny(place, figure.Chips));

    /// <inheritdoc/>
    public string GetToggleLabel(bool isInUse) => isInUse ? "Take off the portal" : "Put on the portal";

    /// <summary>Shows what is on the portal right now, which has to be repeated regularly to follow the
    /// emulator. Tells the user when a portal appears.</summary>
    public async Task RefreshAsync()
    {
        try
        {
            var state = await _portalService.GetStateAsync();
            Show(state);
            if (!IsConnected)
                AnnounceConnection(state.PortalName);
            PortalName = state.PortalName;
            IsOffline = false;
        }
        catch (VirtualPortalException)
        {
            Show(null);
            PortalName = null;
            IsOffline = true;
        }
    }

    /// <summary>Takes a figure off the portal, or adds it if no part of it is there. It takes the place of another one of its kind.</summary>
    public Task ToggleAsync(FigureItem figure) => RunAsync(() => _portalService.ToggleAsync(figure.Chips));

    /// <inheritdoc/>
    public void Edit(FigureItem figure)
    {
        if (figure.Entry is ItemEntry)
            Notifications.ShowWarning($"{figure.Name} stores nothing that can be changed.");
        else
            EditRequested?.Invoke(figure);
    }

    /// <summary>Takes every figure of the app off the portal that some chips are a part of, even if it is still on its way there.</summary>
    /// <exception cref="VirtualPortalException">The emulator refused it.</exception>
    public async Task TakeOffAsync(IReadOnlyList<FigureChip> chips) => await TakeOffAsync(await FindPlacesAsync(chips));

    /// <summary>Takes a figure off the portal for a while, even if it is still on its way there, and every other one that has a part of it. Until
    /// <see cref="ResumeAsync"/>, clicks and drops do nothing, because they could put it back.</summary>
    /// <returns>Whether there was any.</returns>
    /// <exception cref="VirtualPortalException">The emulator refused it.</exception>
    public async Task<bool> SuspendAsync(FigureItem figure)
    {
        _isSuspended = true;
        var places = await FindPlacesAsync(figure.Chips);
        _suspendedFigures = [.. places.Select(place => (place.Index, place.Figure!.Chips))];
        await TakeOffAsync(places);
        return places.Count > 0;
    }

    /// <summary>Puts the figures back on the portal that were taken off for a while, unless the emulator is gone.</summary>
    /// <exception cref="VirtualPortalException">The emulator refused it.</exception>
    public async Task ResumeAsync()
    {
        _isSuspended = false;
        var figures = _suspendedFigures;
        _suspendedFigures = [];
        if (!IsConnected)
            return;

        foreach (var (place, chips) in figures)
            Show(await (Places[place].IsOccupied ? _portalService.AddAsync(chips) : _portalService.PlaceAsync(place, chips)));
    }

    /// <summary>Ends the dragging of a figure: puts it on the place it was dropped on, or takes it off the portal if it was dragged from a place to
    /// somewhere else.</summary>
    /// <param name="source">What the figure was dragged from.</param>
    /// <param name="target">The place below the pointer, or <see langword="null"/> if there is none.</param>
    /// <param name="half">The half of a SWAP Force figure to swap, or <see langword="null"/> to replace whatever is on the place.</param>
    public Task DropAsync(IFigureSource source, PortalPlaceViewModel? target, SwapForceHalf? half = null) => (source, target) switch
    {
        (PortalPlaceViewModel place, null) => RemoveAsync(place),
        ({ Figure: { } figure }, { } place) when half is not null => figure.Chips.FirstOrDefault(chip => chip.Entry is SkylanderEntry entry && entry.Half == half) is { } newHalf
            ? RunAsync(() => _portalService.SwapAsync(place.Index, newHalf))
            : Task.CompletedTask,
        ({ Figure: { Chips.Count: > 0 } figure }, { } place) when place != source => RunAsync(() => _portalService.PlaceAsync(place.Index, figure.Chips)),
        _ => Task.CompletedTask,
    };

    /// <summary>Lets the user pick another half without pointing at a figure, for controllers. If the same half of a figure is being picked already, it is
    /// the turn of the next figure, and after the last one the swap ends.</summary>
    public void SwapNext(SwapForceHalf half)
    {
        var places = Places.Where(place => place.HasHalves).ToList();
        if (places.Count == 0)
        {
            Notifications.ShowWarning("Put a SWAP Force figure on the portal to swap its halves.");
            return;
        }

        var current = Swap is null ? 0 : places.IndexOf(Swap.Place);
        var next = Swap?.Half == half ? current + 1 : current;
        Swap = next < places.Count ? CreateSwap(places[next], half) : null;
    }

    /// <summary>Removes the figures of some games that the app has placed. While the portal is empty, a missing
    /// emulator isn't worth a message.</summary>
    /// <param name="games">The games the figures were made for.</param>
    public Task RemoveGamesAsync(IReadOnlyCollection<SkylanderGame> games) => RunGuardedAsync(async () =>
    {
        try
        {
            Show(await _portalService.RemoveGamesAsync(games));
        }
        catch (VirtualPortalException) when (!Places.Any(place => place.IsOccupied)) { }
    });

    [RelayCommand(CanExecute = nameof(IsSwapping))]
    private void CancelSwap() => Swap = null;

    private void AnnounceConnection(string portalName)
    {
        var title = $"{portalName} connected";
        if (_isExplainingBackgroundInput || _settingsService.Current.Controller.IsBackgroundInputExplained)
        {
            Notifications.ShowSuccess("Figures that you put on the portal now show up in the game.", title);
            return;
        }

        _isExplainingBackgroundInput = true;
        Notifications.ShowNotice(
            new NoticeViewModel(title,
                """
                One more step if you play with a controller: open Configuration → Input/Output in RPCS3 and untick “Enable Background Input”.

                Otherwise the game moves along while you choose a figure here. If the game has a custom configuration, change it there.
                """,
                NoticeAction.Close("Got it") with { IsMain = true }),
            NotificationType.Information,
            onClosed: () => _settingsService.Change(settings => settings.Controller.IsBackgroundInputExplained = true));
    }

    private void ToggleSwap(PortalPlaceViewModel place, SwapForceHalf half) => Swap = Swap?.Place == place && Swap.Half == half ? null : CreateSwap(place, half);

    private HalfSwapViewModel CreateSwap(PortalPlaceViewModel place, SwapForceHalf half)
        => new(place, half, newHalf => RunAsync(() => _portalService.SwapAsync(place.Index, newHalf)), CancelSwap);

    private void Edit(PortalPlaceViewModel place)
    {
        if (place.IsFromApp)
            Edit(place.Figure!);
        else
            Notifications.ShowWarning($"{place.Name} was loaded from another file, so it can't be edited here.");
    }

    private async Task<IReadOnlyList<PortalPlaceViewModel>> FindPlacesAsync(IReadOnlyList<FigureChip> chips)
    {
        // This also waits for all earlier requests, which may still put a figure on the portal. Without an emulator, it would only wait for the connection to fail.
        if (!IsOffline)
            await RefreshAsync();
        return [.. Places.Where(place => place.IsFromApp && HasAny(place, chips))];
    }

    private async Task TakeOffAsync(IReadOnlyList<PortalPlaceViewModel> places)
    {
        foreach (var place in places)
            Show(await _portalService.RemoveAsync(place.Index));
    }

    private static bool HasAny(PortalPlaceViewModel place, IReadOnlyList<FigureChip> chips) => place.Figure?.Chips.Any(chip => chips.Any(chip.Matches)) == true;

    private Task RemoveAsync(PortalPlaceViewModel place) => RunAsync(() => _portalService.RemoveAsync(place.Index));

    private Task RunAsync(Func<Task<PortalState>> request) => _isSuspended ? Task.CompletedTask : RunGuardedAsync(async () => Show(await request()));

    private void Show(PortalState? state)
    {
        // The files of new figures were just created, and those of figures that are no longer there may have been changed right before.
        var newChips = state?.Figures.SelectMany(figure => figure.Chips).Select(chip => chip.Chip).OfType<FigureChip>() ?? [];
        _contentService.Refresh([.. Places.SelectMany(place => place.Figure?.Chips ?? []).Union(newChips)]);
        foreach (var place in Places)
            Show(place, state?.Figures.FirstOrDefault(figure => figure.Place == place.Index));
        if (Swap is not null && Swap.Place.Figure != Swap.Figure)
            Swap = null;
        OnPropertyChanged(nameof(Summary));
        HasSwapForceFigure = Places.Any(place => place.HasHalves);
        FiguresChanged?.Invoke();
    }

    private void Show(PortalPlaceViewModel place, PlacedFigure? figure)
    {
        place.IsFromApp = figure?.IsFromApp == true;
        place.Figure = figure is null ? null : _figureService.Describe(figure);
    }

    partial void OnSwapChanged(HalfSwapViewModel? oldValue, HalfSwapViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.Place.SwappedHalf = null;
        if (newValue is not null)
            newValue.Place.SwappedHalf = newValue.Half;
    }
}
