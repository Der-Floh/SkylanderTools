using Avalonia.Controls.Notifications;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.LifetimeServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.SetupServ;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>Installs and uninstalls an app that runs from a downloaded file, and offers to do so the first time it starts.</summary>
public sealed partial class SetupViewModel(
    AppInfo app,
    IAppSetup setup,
    FileTypeViewModel fileType,
    ISettingsService settings,
    IDialogService dialogs,
    IAppLifetimeService lifetime,
    INotificationService notifications,
    ILogger<SetupViewModel> logger) : ViewModelBase(notifications, logger)
{
    /// <summary>Whether this copy can be installed or uninstalled.</summary>
    public bool IsAvailable => CanInstall || IsInstalled;

    public bool CanInstall => setup.CanInstall;

    public bool IsInstalled => setup.IsInstalled;

    public string StatusText => IsInstalled ? $"Installed in {setup.InstallFolder}." : "This copy runs from the file that you downloaded.";

    public string HelpText => IsInstalled
        ? "Uninstalling keeps your settings and files."
        : app.OpensFiles
            ? $"Installing moves it to {setup.InstallFolder}, adds it to your app menu and lets it open your .sky files."
            : $"Installing moves it to {setup.InstallFolder} and adds it to your app menu.";

    /// <summary>Offers to install the app, but only once until it is uninstalled.</summary>
    public void OfferAtStart()
    {
        if (settings.Current.Setup.WasOffered || !CanInstall)
            return;

        settings.Change(current => current.Setup.WasOffered = true);
        Notifications.ShowNotice(
            new NoticeViewModel($"Install {app.Name}?", $"It gets a place in your app menu{(app.OpensFiles ? " and opens your .sky files" : string.Empty)}. You can also do that later in the settings.",
                new("Install", InstallCommand, IsMain: true), NoticeAction.Close("Not now")),
            NotificationType.Information);
    }

    [RelayCommand(CanExecute = nameof(CanInstall))]
    private Task Install() => RunGuardedAsync(async () =>
    {
        await Task.Run(setup.Install);
        await fileType.UpdateAsync();
        Refresh();
        Notifications.ShowSuccess($"{app.Name} is in your app menu now.", "Installed");
    });

    [RelayCommand(CanExecute = nameof(IsInstalled))]
    private Task Uninstall() => RunGuardedAsync(async () =>
    {
        if (!await dialogs.ConfirmAsync($"Uninstall {app.Name}?", "The app closes and is deleted. Your settings and files stay.", "Uninstall"))
            return;

        await fileType.RemoveAsync();
        await Task.Run(setup.Uninstall);
        settings.Change(current => current.Setup.WasOffered = false);
        Refresh();
        lifetime.Close();
    });

    private void Refresh()
    {
        OnPropertyChanged(string.Empty);
        InstallCommand.NotifyCanExecuteChanged();
        UninstallCommand.NotifyCanExecuteChanged();
    }
}
