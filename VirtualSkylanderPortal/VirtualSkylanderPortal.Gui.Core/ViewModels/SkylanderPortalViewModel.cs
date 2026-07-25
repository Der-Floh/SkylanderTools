using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.Service.PortalServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

public sealed partial class SkylanderPortalViewModel : ViewModelBase
{
    private const int PortalSlotCount = 4;

    private readonly IVirtualPortalService _portalService;

    /// <summary>The four portal slots and their occupants.</summary>
    public ObservableCollection<PortalSlot> PortalSlots { get; } =
    [
        new() { SlotIndex = 0 },
        new() { SlotIndex = 1 },
        new() { SlotIndex = 2 },
        new() { SlotIndex = 3 },
    ];

    /// <summary>The "N / 4 Skylanders on portal" summary text.</summary>
    public string StatusText => $"{PortalSlots.Count(s => s.SkyObject is not null)} / {PortalSlotCount} Skylanders on portal";

    /// <summary>Creates the portal view model over the given virtual portal service.</summary>
    public SkylanderPortalViewModel(INotificationService notificationService, IVirtualPortalService portalService)
        : base(notificationService)
    {
        _portalService = portalService;
    }

    /// <summary>Whether <paramref name="skylander"/> can be added (a slot is free and it isn't already placed).</summary>
    public bool CanAddSkylander(SkyObject skylander) =>
        PortalSlots.Any(s => s.SkyObject is null) &&
        PortalSlots.All(s => s.SkyObject != skylander);

    /// <summary>Places a figure on the portal. With no <paramref name="slot"/> it fills the first empty
    /// slot (the "add" case); with one it targets that slot, relocating the figure or replacing the
    /// occupant (the drag-and-drop case). Optimistic: the failure path rolls the display back.</summary>
    /// <remarks>The rollback assumes the backend is unchanged, which holds when RPCS3 is fully offline
    /// (the first command fails before any change). If RPCS3 drops mid-sequence - after a Remove
    /// succeeds but before Place - the UI and backend can briefly disagree; a true re-sync would need a
    /// slot-read the RPCS3 protocol doesn't expose.</remarks>
    public void PlaceInSlot(SkyObject skylander, PortalSlot? slot = null)
    {
        slot ??= PortalSlots.FirstOrDefault(s => s.SkyObject is null);
        if (slot is null)
            return;

        if (slot.SkyObject == skylander)
            return;

        var sourceSlot = PortalSlots.FirstOrDefault(s => s.SkyObject == skylander);
        var sourceSlotIndex = sourceSlot?.SlotIndex;
        var previous = slot.SkyObject;
        var targetSlotIndex = slot.SlotIndex;

        if (sourceSlot is not null)
            sourceSlot.SkyObject = null;

        slot.SkyObject = skylander;
        OnPropertyChanged(nameof(StatusText));

        _ = RunGuardedAsync(async () =>
        {
            var placed = false;
            try
            {
                await SendPlaceCommandsAsync(skylander, targetSlotIndex, sourceSlotIndex, previous is not null);
                placed = true;
            }
            finally
            {
                if (!placed)
                {
                    slot.SkyObject = previous;
                    if (sourceSlot is not null)
                        sourceSlot.SkyObject = skylander;
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        });
    }

    private async Task SendPlaceCommandsAsync(SkyObject skylander, int targetSlotIndex, int? sourceSlotIndex, bool removePrevious)
    {
        if (sourceSlotIndex.HasValue)
            await _portalService.RemoveAsync(sourceSlotIndex.Value);
        if (removePrevious)
            await _portalService.RemoveAsync(targetSlotIndex);
        await _portalService.PlaceAsync(skylander.CurrentVariant, targetSlotIndex);
    }

    [RelayCommand]
    private void RemoveSkylander(PortalSlot slot)
    {
        var skylander = slot.SkyObject;
        if (skylander is null)
            return;

        slot.SkyObject = null;
        OnPropertyChanged(nameof(StatusText));

        _ = RunGuardedAsync(async () =>
        {
            var removed = false;
            try
            {
                await _portalService.RemoveAsync(slot.SlotIndex);
                removed = true;
            }
            finally
            {
                if (!removed)
                {
                    slot.SkyObject = skylander;
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        });
    }

    /// <summary>Removes every figure from the portal (and the backend, if any were present).</summary>
    [RelayCommand]
    public void ClearPortal()
    {
        var hadFigures = PortalSlots.Any(s => s.SkyObject is not null);

        foreach (var slot in PortalSlots)
        {
            slot.SkyObject = null;
        }

        OnPropertyChanged(nameof(StatusText));

        // Nothing on the portal (e.g. the initial game selection) means no need to reach the backend.
        if (hadFigures)
            _ = RunGuardedAsync(_portalService.ClearAsync);
    }
}
