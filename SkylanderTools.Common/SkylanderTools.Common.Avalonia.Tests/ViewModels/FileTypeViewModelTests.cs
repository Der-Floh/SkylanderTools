using Avalonia.Headless.XUnit;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.SetupServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.Tests.Fakes;
using SkylanderTools.Common.Avalonia.ViewModels;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.ViewModels;

public sealed class FileTypeViewModelTests : IDisposable
{
    private readonly FakeNotificationService _notifications = new();
    private readonly FakeFileTypeService _fileType = new();
    private readonly FakeLauncherService _launcher = new();
    private readonly ServiceProvider _services;
    private readonly FileTypeViewModel _viewModel;

    public FileTypeViewModelTests()
    {
        _services = TestServices.Create(services => services
            .AddSingleton<INotificationService>(_notifications)
            .AddSingleton<IDialogService>(new FakeDialogService())
            .AddSingleton<ILauncherService>(_launcher)
            .AddSingleton<IFileTypeService>(_fileType)
            .AddSingleton<IAppSetup>(new FakeAppSetup()));
        _viewModel = _services.GetRequiredService<FileTypeViewModel>();
    }

    private bool? Choice => _services.GetRequiredService<ISettingsService>().Current.Setup.OpensFigureFiles;

    public void Dispose() => _services.Dispose();

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyAnInstalledApp_RegistersItselfAtStart(bool isInstalled)
    {
        _fileType.IsAutomatic = isInstalled;

        await _viewModel.UpdateAsync();

        Assert.Equal((isInstalled, isInstalled), (_fileType.IsRegistered, _viewModel.OpensFiles));
        Assert.Null(Choice);
    }

    [AvaloniaFact]
    public async Task TheChoiceOfTheUser_LastsForTheNextStart()
    {
        await _viewModel.UpdateAsync();

        await ChooseAsync(false);
        Assert.Equal((false, false), (_fileType.IsRegistered, Choice));
        await _viewModel.UpdateAsync();
        Assert.False(_fileType.IsRegistered);

        await ChooseAsync(true);
        Assert.Equal((true, true), (_fileType.IsRegistered, Choice));
    }

    [AvaloniaFact]
    public async Task AFailure_TurnsTheSwitchBack()
    {
        _fileType.IsAutomatic = false;
        _fileType.Failure = "No space left on device.";

        await ChooseAsync(true);

        Assert.False(_viewModel.OpensFiles);
        Assert.Equal(["Error: No space left on device."], _notifications.Messages);
    }

    [AvaloniaFact]
    public async Task AFailureAtStart_DoesNotBotherTheUser()
    {
        _fileType.Failure = "No space left on device.";

        await _viewModel.UpdateAsync();

        Assert.Empty(_notifications.Messages);
    }

    [AvaloniaFact]
    public async Task AnotherAppThatOnlyTheUserCanReplace_LeadsToTheSystemSettings()
    {
        _fileType.SystemSettingsUrl = "ms-settings:defaultapps";
        await _viewModel.UpdateAsync();
        Assert.False(_viewModel.NeedsSystemSettings);

        _fileType.IsOtherAppChosen = true;
        await _viewModel.UpdateAsync();
        Assert.True(_viewModel.NeedsSystemSettings);
        await _viewModel.OpenSystemSettingsCommand.ExecuteAsync(null);

        Assert.Equal(["ms-settings:defaultapps"], _launcher.OpenedUrls);
    }

    [AvaloniaFact]
    public async Task InstallingAndUninstalling_TakesTheFilesAlong()
    {
        var setup = _services.GetRequiredService<SetupViewModel>();

        await setup.InstallCommand.ExecuteAsync(null);
        Assert.True(_fileType.IsRegistered);

        await setup.UninstallCommand.ExecuteAsync(null);
        Assert.False(_fileType.IsRegistered);
    }

    [AvaloniaFact]
    public async Task ACopyThatCannotBeRegistered_HasNoSwitch()
    {
        _fileType.IsSupported = false;

        await _viewModel.UpdateAsync();
        await _viewModel.RemoveAsync();

        Assert.Equal((false, false, false), (_viewModel.IsAvailable, _viewModel.OpensFiles, _fileType.IsRegistered));
    }

    private async Task ChooseAsync(bool opensFiles)
    {
        _viewModel.OpensFiles = opensFiles;
        await (_viewModel.ChangeCommand.ExecutionTask ?? Task.CompletedTask);
    }
}
