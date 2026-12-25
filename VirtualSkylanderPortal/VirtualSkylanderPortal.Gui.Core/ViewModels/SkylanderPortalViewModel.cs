using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;
using VirtualSkylanderPortal.Gui.Core.Service.PortalServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>The portal panel. It always shows what the emulator reports, never what the app assumes.</summary>
public sealed class SkylanderPortalViewModel : ViewModelBase
{
    private readonly IVirtualPortalService _portalService;
    private readonly IFigureService _figureService;
    private bool? _isConnected;

    /// <summary>The slots of the portal.</summary>
    public IReadOnlyList<PortalSlotViewModel> Slots { get; }

    /// <summary>How many slots are taken, as text.</summary>
    public string StatusText => $"{Slots.Count(slot => slot.IsOccupied)} / {Slots.Count} Skylanders on portal";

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

    /// <summary>Shows what is on the portal right now, which has to be repeated regularly to follow the
    /// emulator. Tells the user when a portal appears, and once if there is none in the first place.</summary>
    public async Task RefreshAsync()
    {
        try
        {
            var state = await _portalService.GetStateAsync();
            Show(state);
            if (_isConnected != true)
                Notifications.ShowSuccess("Connected to the virtual portal.", state.PortalName);
            _isConnected = true;
        }
        catch (VirtualPortalException ex)
        {
            Show(null);
            if (_isConnected is null)
                Notifications.ShowWarning(ex.Message, "Virtual portal");
            _isConnected = false;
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
        OnPropertyChanged(nameof(StatusText));
    }
}
