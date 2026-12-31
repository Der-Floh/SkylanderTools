using Avalonia.Headless.XUnit;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.LifetimeServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.SetupServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.Tests.Fakes;
using SkylanderTools.Common.Avalonia.ViewModels;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.ViewModels;

public sealed class SetupViewModelTests : IDisposable
{
    private readonly FakeNotificationService _notifications = new();
    private readonly FakeDialogService _dialogs = new();
    private ServiceProvider? _services;

    public void Dispose() => _services?.Dispose();

    [AvaloniaFact]
    public async Task ADownloadedCopy_OffersOnceToInstallItself()
    {
        var viewModel = Create(new FakeAppSetup());
        viewModel.OfferAtStart();
        viewModel.OfferAtStart();

        var notice = Assert.IsType<NoticeViewModel>(Assert.Single(_notifications.Notices));
        Assert.Equal("Install Test App?", notice.Title);
        Assert.Equal(["Install", "Not now"], notice.Actions.Select(action => action.Label));
        await Assert.IsType<IAsyncRelayCommand>(notice.Actions[0].Command, exactMatch: false).ExecuteAsync(null);

        Assert.Equal(["Installed: Test App is in your app menu now."], _notifications.Messages);
        Assert.Equal((true, false, true), (viewModel.IsAvailable, viewModel.CanInstall, viewModel.IsInstalled));
        Assert.Equal("Installed in /home/test/.local/bin.", viewModel.StatusText);
        Assert.False(viewModel.InstallCommand.CanExecute(null));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheOffer_MentionsFigureFilesIfTheAppOpensThem(bool opensFiles)
    {
        var viewModel = Create(new FakeAppSetup(), opensFiles);

        viewModel.OfferAtStart();

        Assert.Equal(opensFiles, Assert.IsType<NoticeViewModel>(Assert.Single(_notifications.Notices)).Message.Contains(".sky files", StringComparison.Ordinal));
        Assert.Equal(opensFiles, viewModel.HelpText.Contains(".sky files", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void ACopyThatCannotInstallItself_OffersNothing()
    {
        var viewModel = Create(new NoAppSetup());

        viewModel.OfferAtStart();

        Assert.Empty(_notifications.Notices);
        Assert.False(viewModel.IsAvailable);
    }

    [AvaloniaFact]
    public async Task AnInstallThatFails_SaysWhy()
    {
        var viewModel = Create(new FakeAppSetup { Failure = "No space left on device." });

        await viewModel.InstallCommand.ExecuteAsync(null);

        Assert.Equal(["Error: No space left on device."], _notifications.Messages);
        Assert.True(viewModel.InstallCommand.CanExecute(null));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Uninstall_AsksFirstAndClosesTheApp(bool isConfirmed)
    {
        var viewModel = Create(new FakeAppSetup());
        viewModel.OfferAtStart();
        await viewModel.InstallCommand.ExecuteAsync(null);
        _dialogs.Answer = isConfirmed;

        await viewModel.UninstallCommand.ExecuteAsync(null);

        Assert.Single(_dialogs.Questions);
        Assert.Equal(!isConfirmed, viewModel.IsInstalled);
        Assert.Equal(!isConfirmed, _services!.GetRequiredService<ISettingsService>().Current.Setup.WasOffered);
        Assert.Equal(isConfirmed ? 1 : 0, Assert.IsType<FakeAppLifetimeService>(_services!.GetRequiredService<IAppLifetimeService>()).CloseCount);
    }

    private SetupViewModel Create(IAppSetup setup, bool opensFiles = false)
    {
        _services = TestServices.Create(services => services
            .AddSingleton(TestServices.App with { OpensFiles = opensFiles })
            .AddSingleton<INotificationService>(_notifications)
            .AddSingleton<IDialogService>(_dialogs)
            .AddSingleton(setup));
        return _services.GetRequiredService<SetupViewModel>();
    }
}
