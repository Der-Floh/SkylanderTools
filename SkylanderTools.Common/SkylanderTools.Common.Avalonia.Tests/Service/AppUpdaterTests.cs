using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Service.LifetimeServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;
using SkylanderTools.Common.Avalonia.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Service;

public sealed class AppUpdaterTests : IDisposable
{
    private readonly FakeUpdateService _updates = new();
    private readonly FakeAppInstallation _installation = new();
    private ServiceProvider? _services;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _services?.Dispose();
        _installation.Dispose();
    }

    [Fact]
    public async Task Prepare_DownloadsTheFileThisCopyUpdatesFrom()
    {
        var updater = Create();

        Assert.True(await updater.PrepareAsync(TestReleases.Newer, Token));

        Assert.Equal([TestReleases.PortableZip], _updates.Downloads);
        Assert.Equal("1.1.0", updater.ReadyVersion);
        Assert.False(File.Exists(_installation.UpdateDownloadPath));
    }

    [Theory]
    [InlineData(FakeAppInstallation.AssetName, false)]
    [InlineData("Test.App-win-arm64-Portable.zip", true)]
    public async Task Prepare_WithoutAMatchingFileThatHasAChecksum_DownloadsNothing(string name, bool hasChecksum)
    {
        var updater = Create();
        var asset = TestReleases.PortableZip with { Name = name, Sha256 = hasChecksum ? TestReleases.PortableZip.Sha256 : null };

        Assert.False(await updater.PrepareAsync(TestReleases.Newer with { Assets = [asset] }, Token));

        Assert.Empty(_updates.Downloads);
        Assert.Null(updater.ReadyVersion);
    }

    [Fact]
    public async Task Prepare_InACopyThatCannotUpdateItself_DownloadsNothing()
    {
        using var installation = new FakeAppInstallation { CanInstallUpdates = false };
        var updater = Create(installation: installation);

        Assert.False(updater.CanInstallUpdates);
        Assert.False(await updater.PrepareAsync(TestReleases.Newer, Token));
        Assert.Empty(_updates.Downloads);
    }

    [Fact]
    public async Task Prepare_WithADownloadOfAnotherApp_FailsAndDeletesIt()
    {
        using var installation = new FakeAppInstallation { PreparationFailure = "The package is for another app." };
        var updater = Create(installation: installation);

        var exception = await Assert.ThrowsAsync<UpdateException>(() => updater.PrepareAsync(TestReleases.Newer, Token));

        Assert.Equal("The package is for another app.", exception.Message);
        Assert.Null(updater.ReadyVersion);
        Assert.False(File.Exists(installation.UpdateDownloadPath));
    }

    [Fact]
    public async Task Prepare_Twice_DownloadsOnce()
    {
        var updater = await CreateWithReadyUpdateAsync();

        Assert.True(await updater.PrepareAsync(TestReleases.Newer, Token));

        Assert.Single(_updates.Downloads);
    }

    [Fact]
    public async Task InstallIfReady_InstallsOnceWithoutARestart()
    {
        var updater = await CreateWithReadyUpdateAsync();

        updater.InstallIfReady();
        updater.InstallIfReady();

        Assert.Equal([false], _installation.Installs);
        Assert.Equal(0, Lifetime.CloseCount);
    }

    [Fact]
    public void InstallIfReady_WithoutAnUpdate_InstallsNothing()
    {
        Create().InstallIfReady();

        Assert.Empty(_installation.Installs);
    }

    [Fact]
    public async Task InstallIfReady_WhileAutomaticInstallsAreOff_InstallsNothing()
    {
        var updater = await CreateWithReadyUpdateAsync();
        Settings.Current.Update.InstallAutomatically = false;

        updater.InstallIfReady();

        Assert.Empty(_installation.Installs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RestartToInstall_ClosesTheAppAndStartsItAgain(bool installAutomatically)
    {
        var updater = await CreateWithReadyUpdateAsync();
        Settings.Current.Update.InstallAutomatically = installAutomatically;

        updater.RestartToInstall();
        updater.InstallIfReady();

        Assert.Equal(1, Lifetime.CloseCount);
        Assert.Equal([true], _installation.Installs);
    }

    private FakeAppLifetimeService Lifetime => (FakeAppLifetimeService)_services!.GetRequiredService<IAppLifetimeService>();

    private ISettingsService Settings => _services!.GetRequiredService<ISettingsService>();

    private IAppUpdater Create(FakeAppInstallation? installation = null)
    {
        _services = TestServices.Create(services => services
            .AddSingleton<IUpdateService>(_updates)
            .AddSingleton<IAppInstallation>(installation ?? _installation));
        return _services.GetRequiredService<IAppUpdater>();
    }

    private async Task<IAppUpdater> CreateWithReadyUpdateAsync()
    {
        var updater = Create();
        await updater.PrepareAsync(TestReleases.Newer, Token);
        return updater;
    }
}
