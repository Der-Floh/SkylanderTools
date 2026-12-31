using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Common.Avalonia.ViewModels;

using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.FigureTransferServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The settings for the folder with the figures, and what the user can do with all of them at once.</summary>
/// <param name="options">Knows the folder of the app.</param>
/// <param name="store">Keeps the figures in the folder.</param>
/// <param name="contentService">Tells the lists about new figures.</param>
/// <param name="transferService">Exports and imports figures.</param>
/// <param name="dialogs">Asks whether to bring the figures along to another folder.</param>
/// <param name="settingsService">Remembers the folder.</param>
/// <param name="storageService">Lets the user pick folders.</param>
/// <param name="launcher">Shows files and folders in the file manager.</param>
/// <param name="notificationService">Tells the user about results and failures.</param>
/// <param name="logger">Receives the details of failures.</param>
public sealed partial class FigureFolderViewModel(
    VirtualFigureStoreOptions options,
    IVirtualFigureStore store,
    IFigureContentService contentService,
    IFigureTransferService transferService,
    IDialogService dialogs,
    ISettingsService settingsService,
    IStorageService storageService,
    ILauncherService launcher,
    INotificationService notificationService,
    ILogger<FigureFolderViewModel> logger) : ViewModelBase(notificationService, logger), ISettingsSection
{
    public string Folder => store.Folder;

    /// <summary>Whether the user has chosen the folder.</summary>
    public bool IsChosen => settingsService.Current.Figures.Folder is not null;

    [RelayCommand]
    private Task Open() => RunGuardedAsync(() =>
    {
        store.PrepareFolder();
        return launcher.OpenFolderAsync(Folder);
    });

    [RelayCommand]
    private Task Choose() => RunGuardedAsync(async () =>
    {
        if (await storageService.PickFolderAsync("Choose the folder for your figures") is { } folder)
            await ChangeFolderAsync(folder == options.Folder ? null : folder);
    });

    [RelayCommand]
    private Task Reset() => RunGuardedAsync(() => ChangeFolderAsync(null));

    [RelayCommand]
    private Task Import() => RunGuardedAsync(async () =>
    {
        if (await storageService.PickFolderAsync("Choose the folder to import figures from") is not { } folder)
            return;

        await contentService.RefreshAsync();
        await TransferAsync(async () => Report(await transferService.ImportAsync(folder)));
    });

    [RelayCommand]
    private Task Export() => RunGuardedAsync(async () =>
    {
        if (await storageService.PickFolderAsync("Choose the folder for the zip file") is not { } folder)
            return;

        if (await transferService.ExportAsync(folder) is { } export)
            Notifications.ShowSuccess(export.Path, $"Exported {CountFiles(export.FileCount)} to", () => launcher.RevealFileAsync(export.Path));
        else
            Notifications.ShowWarning("You haven't used any figures yet.", "Nothing to export");
    });

    private async Task ChangeFolderAsync(string? folder)
    {
        var (oldFolder, hadFigures) = (Folder, !store.IsEmpty);
        settingsService.Change(settings => settings.Figures.Folder = folder);
        OnPropertyChanged(nameof(Folder));
        OnPropertyChanged(nameof(IsChosen));

        await contentService.RefreshAsync();
        if (hadFigures && store.IsEmpty && await dialogs.ConfirmAsync(
            "Copy your figures to this folder?",
            "There are none in it yet, so every figure would start from scratch. The old files stay where they are.",
            "Copy",
            "Don't copy"))
        {
            await TransferAsync(async () => ReportAdded("Copied", await transferService.CopyAsync(oldFolder)));
        }
    }

    // Even if it fails, some files can be there already.
    private async Task TransferAsync(Func<Task> transfer)
    {
        try
        {
            await transfer();
        }
        finally
        {
            await contentService.RefreshAsync();
        }
    }

    private void Report(ImportSummary import)
    {
        if (import is { AddedCount: 0, KnownCount: 0, UnknownCount: 0 })
        {
            Notifications.ShowWarning("There are no .sky files in this folder.", "Nothing to import");
            return;
        }

        var message = string.Join(' ', new[]
        {
            import.KnownCount > 0 ? $"{CountFiles(import.KnownCount)} {(import.KnownCount == 1 ? "was" : "were")} already there." : null,
            import.UnknownCount > 0 ? $"{CountFiles(import.UnknownCount)} {(import.UnknownCount == 1 ? "holds" : "hold")} no known figure." : null,
        }.OfType<string>());
        if (import.AddedCount > 0)
            ReportAdded("Added", import.AddedCount, message);
        else
            Notifications.ShowWarning(message, "Nothing new");
    }

    private void ReportAdded(string verb, int count, string message = "")
        => Notifications.ShowSuccess(message.Length > 0 ? message : count == 1 ? "It is in the list now." : "All of them are in the lists now.", $"{verb} {CountFiles(count)}");

    private static string CountFiles(int count) => count == 1 ? "1 file" : $"{count} files";
}
