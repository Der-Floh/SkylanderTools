using Avalonia.Headless.XUnit;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.LifetimeServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.Tests.Fakes;
using SkylanderTools.Common.Avalonia.ViewModels;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.ViewModels;

public sealed class UpdateViewModelTests : IDisposable
{
    private readonly FakeAppInstallation _installation = new();
    private ServiceProvider? _services;

    private FakeNotificationService Notifications => (FakeNotificationService)_services!.GetRequiredService<INotificationService>();

    private FakeLauncherService Launcher => (FakeLauncherService)_services!.GetRequiredService<ILauncherService>();

    private FakeAppLifetimeService Lifetime => (FakeAppLifetimeService)_services!.GetRequiredService<IAppLifetimeService>();

    private ISettingsService Settings => _services!.GetRequiredService<ISettingsService>();

    public void Dispose()
    {
        _services?.Dispose();
        _installation.Dispose();
    }

    [AvaloniaFact]
    public async Task CheckAtStart_PointsOutANewerRelease()
    {
        var viewModel = Create(new FakeUpdateService { NewerRelease = TestReleases.Newer });

        await viewModel.CheckAtStartAsync();
        var notice = GetNotice();
        notice.Actions.Single(action => action.Label == "Open release").Command.Execute(null);

        Assert.Equal("Test App 1.1.0 is out. You have 1.0.0.", notice.Message);
        Assert.Equal("Version 1.1.0 is out.", viewModel.StatusText);
        Assert.Equal([TestReleases.Newer.PageUrl.AbsoluteUri], Launcher.OpenedUrls);
    }

    [AvaloniaFact]
    public async Task DontShowAgain_TurnsTheCheckOffForGood()
    {
        var updates = new FakeUpdateService { NewerRelease = TestReleases.Newer };
        var viewModel = Create(updates);
        await viewModel.CheckAtStartAsync();

        GetNotice().Actions.Single(action => action.Label == "Don't show again").Command.Execute(null);
        await viewModel.CheckAtStartAsync();

        Assert.False(viewModel.CheckAtStart);
        Assert.False(Settings.Current.Update.CheckAtStart);
        Assert.Equal(1, updates.CheckCount);
    }

    [AvaloniaFact]
    public async Task CheckAtStart_WithoutAConnection_StaysQuiet()
    {
        var viewModel = Create(new FakeUpdateService { Failure = "No such host is known." });

        await viewModel.CheckAtStartAsync();

        Assert.Empty(Notifications.Messages);
        Assert.Empty(Notifications.Notices);
        Assert.Equal("The check for updates failed: No such host is known.", viewModel.StatusText);
        Assert.True(viewModel.CheckCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task Check_WithTheNewestVersion_SaysSo()
    {
        var viewModel = Create(new FakeUpdateService());

        await viewModel.CheckCommand.ExecuteAsync(null);

        Assert.Equal("Test App 1.0.0 is the newest version.", viewModel.StatusText);
        Assert.False(viewModel.OpenReleaseCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task Check_ShowsTheResultInTheSettingsInsteadOfANotice()
    {
        var viewModel = Create(new FakeUpdateService { NewerRelease = TestReleases.Newer });

        await viewModel.CheckCommand.ExecuteAsync(null);

        Assert.Empty(Notifications.Notices);
        Assert.True(viewModel.OpenReleaseCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task ACopyWithoutReleases_NeverChecks()
    {
        var updates = new FakeUpdateService { CanCheck = false };
        var viewModel = Create(updates, _installation);

        await viewModel.CheckAtStartAsync();

        Assert.Equal(0, updates.CheckCount);
        Assert.False(viewModel.CanInstall);
        Assert.False(viewModel.CheckCommand.CanExecute(null));
        Assert.NotNull(viewModel.NoCheckReason);
    }

    [AvaloniaFact]
    public async Task CheckAtStart_InAnInstalledCopy_DownloadsTheUpdate()
    {
        var updates = new FakeUpdateService { NewerRelease = TestReleases.Newer };
        var viewModel = Create(updates, _installation);

        await viewModel.CheckAtStartAsync();

        var notice = GetNotice();
        Assert.Equal("Test App 1.1.0 installs when you close the app.", notice.Message);
        Assert.Single(updates.Downloads);
        Assert.True(viewModel.IsUpdateReady);

        notice.Actions.Single(action => action.Label == "Restart now").Command.Execute(null);
        Assert.Equal(1, Lifetime.CloseCount);
    }

    [AvaloniaFact]
    public async Task CheckAtStart_WhileAutomaticInstallsAreOff_OnlyPointsTheReleaseOut()
    {
        var updates = new FakeUpdateService { NewerRelease = TestReleases.Newer };
        var viewModel = Create(updates, _installation);
        viewModel.InstallAutomatically = false;

        await viewModel.CheckAtStartAsync();

        Assert.Equal("Update available", GetNotice().Title);
        Assert.Empty(updates.Downloads);
        Assert.False(Settings.Current.Update.InstallAutomatically);
    }

    [AvaloniaFact]
    public async Task ADownloadThatFails_LeavesTheReleasePage()
    {
        var viewModel = Create(new FakeUpdateService { NewerRelease = TestReleases.Newer, DownloadFailure = "Connection reset." }, _installation);

        await viewModel.CheckAtStartAsync();

        Assert.Equal("Update available", GetNotice().Title);
        Assert.Equal("The download of version 1.1.0 failed: Connection reset.", viewModel.StatusText);
        Assert.True(viewModel.OpenReleaseCommand.CanExecute(null));
        Assert.False(viewModel.RestartCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task TurningAutomaticInstallsOff_KeepsADownloadedUpdateForRestartNow()
    {
        var viewModel = Create(new FakeUpdateService { NewerRelease = TestReleases.Newer }, _installation);
        await viewModel.CheckCommand.ExecuteAsync(null);

        viewModel.InstallAutomatically = false;

        Assert.Equal("Version 1.1.0 is downloaded. “Restart now” installs it.", viewModel.StatusText);
        Assert.True(viewModel.RestartCommand.CanExecute(null));
    }

    private NoticeViewModel GetNotice() => Assert.IsType<NoticeViewModel>(Assert.Single(Notifications.Notices));

    private UpdateViewModel Create(FakeUpdateService updates, FakeAppInstallation? installation = null)
    {
        _services = TestServices.Create(services =>
        {
            services.AddSingleton<IUpdateService>(updates);
            services.AddSingleton<INotificationService, FakeNotificationService>();
            if (installation is not null)
                services.AddSingleton<IAppInstallation>(installation);
        });
        return _services.GetRequiredService<UpdateViewModel>();
    }
}
