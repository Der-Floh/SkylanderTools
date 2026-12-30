using Avalonia.Controls.Notifications;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Data.Updates;
using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>Shows the running version and looks for a newer release at start or when asked. A copy that can
/// update itself downloads it and installs it when the app closes. Any other copy points it out with a notice that opens its page.</summary>
public sealed partial class UpdateViewModel : ViewModelBase
{
    private readonly AppInfo _app;
    private readonly IUpdateService _updates;
    private readonly IAppUpdater _updater;
    private readonly ISettingsService _settings;
    private readonly ILauncherService _launcher;
    private readonly ILogger<UpdateViewModel> _logger;

    public UpdateViewModel(
        AppInfo app,
        IUpdateService updates,
        IAppUpdater updater,
        ISettingsService settings,
        ILauncherService launcher,
        INotificationService notifications,
        ILogger<UpdateViewModel> logger) : base(notifications, logger)
    {
        _app = app;
        _updates = updates;
        _updater = updater;
        _settings = settings;
        _launcher = launcher;
        _logger = logger;
        CheckAtStart = settings.Current.Update.CheckAtStart;
        InstallAutomatically = settings.Current.Update.InstallAutomatically;
    }

    public string Version => _updates.CurrentVersion;

    public string VersionText => $"{_app.Name} {Version}";

    public bool CanCheck => _updates.CanCheck;

    /// <summary>Whether this copy downloads and installs newer releases by itself.</summary>
    public bool CanInstall => CanCheck && _updater.CanInstallUpdates;

    /// <summary>Why there is no check, or <see langword="null"/> where there is one.</summary>
    public string? NoCheckReason
    {
        get
        {
            if (CanCheck)
                return null;
            return OperatingSystem.IsBrowser()
                ? "The web version always runs the newest release."
                : "This is a development build, which has no newer release.";
        }
    }

    [ObservableProperty]
    public partial bool CheckAtStart { get; set; }

    [ObservableProperty]
    public partial bool InstallAutomatically { get; set; }

    [ObservableProperty]
    public partial string? StatusText { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand))]
    public partial bool IsChecking { get; private set; }

    /// <summary>The newer release that the last check found, if there was one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNewerRelease), nameof(IsUpdateReady))]
    [NotifyCanExecuteChangedFor(nameof(OpenReleaseCommand), nameof(RestartCommand))]
    public partial AppRelease? NewerRelease { get; private set; }

    public bool HasNewerRelease => NewerRelease is not null;

    /// <summary>Whether the newer release is downloaded and waits to be installed.</summary>
    public bool IsUpdateReady => NewerRelease is { } release && release.Version == _updater.ReadyVersion;

    private bool CanCheckNow => CanCheck && !IsChecking;

    /// <summary>Looks for a newer release if the user wants that at start. A check that fails is only logged then.</summary>
    public Task CheckAtStartAsync() => CanCheck && CheckAtStart ? LookForReleaseAsync(isAtStart: true) : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanCheckNow))]
    private Task Check() => LookForReleaseAsync(isAtStart: false);

    [RelayCommand(CanExecute = nameof(HasNewerRelease))]
    private Task OpenRelease() => RunGuardedAsync(() => _launcher.OpenUrlAsync(NewerRelease!.PageUrl.AbsoluteUri));

    [RelayCommand(CanExecute = nameof(IsUpdateReady))]
    private void Restart() => _updater.RestartToInstall();

    [RelayCommand]
    private void StopNotices() => CheckAtStart = false;

    partial void OnCheckAtStartChanged(bool value)
    {
        if (value != _settings.Current.Update.CheckAtStart)
            _settings.Change(settings => settings.Update.CheckAtStart = value);
    }

    partial void OnInstallAutomaticallyChanged(bool value)
    {
        if (value == _settings.Current.Update.InstallAutomatically)
            return;

        _settings.Change(settings => settings.Update.InstallAutomatically = value);
        if (IsUpdateReady)
            StatusText = DescribeReady(NewerRelease!);
    }

    private async Task LookForReleaseAsync(bool isAtStart)
    {
        IsChecking = true;
        try
        {
            StatusText = "Looking for a newer version…";
            NewerRelease = await _updates.FindNewerReleaseAsync();
            if (NewerRelease is not { } release)
            {
                StatusText = $"{VersionText} is the newest version.";
                return;
            }

            StatusText = $"Version {release.Version} is out.";
            var isReady = await TryPrepareAsync(release);
            if (isAtStart)
                PointOut(release, isReady);
        }
        catch (UpdateException ex)
        {
            _logger.LogWarning(ex, "The check for a newer version failed");
            StatusText = $"The check for updates failed: {ex.Message}";
        }
        finally
        {
            IsChecking = false;
        }
    }

    private async Task<bool> TryPrepareAsync(AppRelease release)
    {
        if (!CanInstall || !InstallAutomatically)
            return false;

        try
        {
            StatusText = $"Downloading version {release.Version}…";
            var isReady = await _updater.PrepareAsync(release);
            StatusText = isReady ? DescribeReady(release) : $"Version {release.Version} is out.";
            OnPropertyChanged(nameof(IsUpdateReady));
            RestartCommand.NotifyCanExecuteChanged();
            return isReady;
        }
        catch (UpdateException ex)
        {
            _logger.LogWarning(ex, "Update {Version} could not be downloaded", release.Version);
            StatusText = $"The download of version {release.Version} failed: {ex.Message}";
            return false;
        }
    }

    private void PointOut(AppRelease release, bool isReady)
    {
        if (isReady)
        {
            Notifications.ShowNotice(
                new NoticeViewModel("Update ready", $"{_app.Name} {release.Version} installs when you close the app.", new("Restart now", RestartCommand, IsMain: true), NoticeAction.Close("Later")),
                NotificationType.Success);
            return;
        }

        Notifications.ShowNotice(
            new NoticeViewModel("Update available", $"{_app.Name} {release.Version} is out. You have {Version}.",
                new("Open release", OpenReleaseCommand, IsMain: true), NoticeAction.Close("Dismiss"), new("Don't show again", StopNoticesCommand)),
            NotificationType.Information);
    }

    private string DescribeReady(AppRelease release) => InstallAutomatically
        ? $"Version {release.Version} installs when you close the app."
        : $"Version {release.Version} is downloaded. “Restart now” installs it.";
}
