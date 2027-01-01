using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>Creates and deletes further figures of the same kind.</summary>
/// <param name="portal">Lets go of a figure before it is deleted.</param>
/// <param name="store">Keeps the files of the figures.</param>
/// <param name="contentService">Tells the lists about the changes.</param>
/// <param name="dialogs">Asks before a figure is deleted.</param>
/// <param name="notificationService">Tells the user about failures.</param>
/// <param name="logger">Receives the details of failures.</param>
public sealed class FigureCopiesViewModel(
    SkylanderPortalViewModel portal,
    IVirtualFigureStore store,
    IFigureContentService contentService,
    IDialogService dialogs,
    INotificationService notificationService,
    ILogger<FigureCopiesViewModel> logger) : ViewModelBase(notificationService, logger)
{
    /// <summary>Whether there are more figures of the same kind.</summary>
    public bool HasOthers(FigureItem figure) => store.GetChips(figure.Entry!).Count > 1;

    /// <summary>Creates another figure of the same kind, which nobody has played with yet.</summary>
    /// <param name="figure">One of its kind.</param>
    /// <returns>The first chip of the new figure, or <see langword="null"/> if it could not be created.</returns>
    public async Task<FigureChip?> AddAsync(FigureItem figure)
    {
        FigureChip? added = null;
        await RunGuardedAsync(async () =>
        {
            added = (await Task.Run(() => store.Add([.. figure.Chips.Select(chip => chip.Entry)])))[0];
            await contentService.RefreshAsync();
        });
        return added;
    }

    /// <summary>Tells about a new figure that isn't where the user added it. An empty crystal is on another card than an Imaginator.</summary>
    public void TellAbout(FigureChip chip) => Notifications.ShowSuccess($"{FigureItem.Join(" ", chip.Entry.DisplayName, chip.Suffix)} is in the list now.", "Added");

    /// <summary>Asks whether a figure is to be deleted.</summary>
    public Task<bool> ConfirmDeletionAsync(FigureItem figure)
        => dialogs.ConfirmAsync($"Delete {FigureItem.Join(" ", figure.Name, figure.Label)}?", "Its file and everything that you have reached with it are gone for good.", "Delete");

    /// <summary>Takes a figure off the portal and deletes its files.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="chips">The chips of the figure that no other one needs.</param>
    public Task DeleteAsync(FigureItem figure, IReadOnlyList<FigureChip> chips) => RunGuardedAsync(async () =>
    {
        await portal.TakeOffAsync(chips);
        if (chips.Any(store.IsInUse))
            throw new VirtualPortalException($"{figure.Name} is loaded in {portal.PortalName ?? "another program"}, so it can’t be deleted. Take it off there first.");

        await Task.Run(() =>
        {
            foreach (var chip in chips)
                store.Delete(chip);
        });
        await contentService.RefreshAsync();
    });
}
