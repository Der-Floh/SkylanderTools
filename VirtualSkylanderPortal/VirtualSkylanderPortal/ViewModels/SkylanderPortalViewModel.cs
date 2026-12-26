using CommunityToolkit.Mvvm.ComponentModel;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.PortalServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The portal panel. It always shows what the emulator reports, never what the app assumes.</summary>
public sealed partial class SkylanderPortalViewModel : ViewModelBase
{
    private readonly IVirtualPortalService _portalService;
    private readonly IFigureService _figureService;

    /// <summary>Raised when other figures are on the portal than before.</summary>
    public event Action? FiguresChanged;

    /// <summary>The slots of the portal.</summary>
    public IReadOnlyList<PortalSlotViewModel> Slots { get; }

    /// <summary>The name of the emulator that the app is connected to, or <see langword="null"/> if there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected), nameof(ConnectionText), nameof(StatusText))]
    public partial string? PortalName { get; private set; }

    /// <summary>Whether the app looked for an emulator and found none.</summary>
    [ObservableProperty]
    public partial bool IsOffline { get; private set; }

    public bool IsConnected => PortalName is not null;

    public string ConnectionText => IsConnected ? $"{PortalName} connected" : "Not connected";

    public string StatusText => IsConnected ? $"Connected to {PortalName}" : "Looking for RPCS3…";

    /// <summary>How many slots are taken, as text.</summary>
    public string Summary => $"{Slots.Count(slot => slot.IsOccupied)} of {Slots.Count}";

    /// <summary>Creates the panel.</summary>
    public SkylanderPortalViewModel(
        IVirtualPortalService portalService,
        IFigureService figureService,
        INotificationService notificationService,
        ILogger<SkylanderPortalViewModel> logger) : base(notificationService, logger)
    {
        _portalService = portalService;
        _figureService = figureService;
        Slots = [.. Enumerable.Range(0, portalService.SlotCount).Select(index => new PortalSlotViewModel(index, RemoveAsync))];
    }

    /// <summary>Whether a figure is on the portal.</summary>
    public bool Contains(SkyObjectEntry entry) => Slots.Any(slot => slot.Figure?.Entry == entry);

    /// <summary>Shows what is on the portal right now, which has to be repeated regularly to follow the
    /// emulator. Tells the user when a portal appears.</summary>
    public async Task RefreshAsync()
    {
        try
        {
            var state = await _portalService.GetStateAsync();
            Show(state);
            if (!IsConnected)
                Notifications.ShowSuccess("Figures that you put on the portal now show up in the game.", $"{state.PortalName} connected");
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

    /// <summary>Places a figure on the first free slot.</summary>
    public Task AddAsync(SkyObjectEntry entry) => RunAsync(() => _portalService.AddAsync(entry));

    /// <summary>Removes a figure that is on the portal, or adds it if it isn't.</summary>
    public Task ToggleAsync(SkyObjectEntry entry) => RunAsync(() => _portalService.ToggleAsync(entry));

    /// <summary>Ends the dragging of a figure: places it on the slot it was dropped on, or takes it off the
    /// portal if it was dragged from a slot to somewhere else.</summary>
    /// <param name="source">What the figure was dragged from.</param>
    /// <param name="target">The slot below the pointer, or <see langword="null"/> if there is none.</param>
    public Task DropAsync(IFigureSource source, PortalSlotViewModel? target) => (source, target) switch
    {
        (PortalSlotViewModel slot, null) => RemoveAsync(slot),
        ({ Figure.Entry: { } entry }, { } slot) when slot != source => RunAsync(() => _portalService.PlaceAsync(entry, slot.Index)),
        _ => Task.CompletedTask,
    };

    /// <summary>Removes the figures of a game that the app has placed. While the portal is empty, a missing
    /// emulator isn't worth a message.</summary>
    /// <param name="game">The game the figures were made for.</param>
    public Task RemoveGameAsync(SkylanderGame game) => RunGuardedAsync(async () =>
    {
        try
        {
            Show(await _portalService.RemoveGameAsync(game));
        }
        catch (VirtualPortalException) when (!Slots.Any(slot => slot.IsOccupied)) { }
    });

    private Task RemoveAsync(PortalSlotViewModel slot) => RunAsync(() => _portalService.RemoveAsync(slot.Index));

    private Task RunAsync(Func<Task<PortalState>> request) => RunGuardedAsync(async () => Show(await request()));

    private void Show(PortalState? state)
    {
        foreach (var slot in Slots)
            slot.Figure = state?.Figures.FirstOrDefault(figure => figure.Slot == slot.Index) is { } figure ? _figureService.Describe(figure) : null;
        OnPropertyChanged(nameof(Summary));
        FiguresChanged?.Invoke();
    }
}
