using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Desktop;

using Velopack.Locators;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop;

[SupportedOSPlatform("linux")]
public sealed class AppImageInstallationTests : IDisposable
{
    private const string FileName = "Any name.AppImage";
    private const string UpdaterPath = "/tmp/.mount_test/usr/bin/UpdateNix";

    private readonly TemporaryFolder _folder = new();
    private readonly FakeLocator _locator = new();
    private readonly AppImage _appImage;
    private readonly AppImageInstallation _installation;

    public AppImageInstallationTests()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "AppImages only exist on Linux.");

        _appImage = new AppImage(_folder.Combine(FileName), "/tmp/.mount_test");
        File.WriteAllText(_appImage.Path, "old");
        _installation = new AppImageInstallation(_appImage, _locator, NullLogger<AppImageInstallation>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task AnUpdate_TakesThePlaceOfTheAppImageUnderItsOwnName()
    {
        Assert.Equal("Test.App-linux-x64.AppImage", _installation.UpdateAssetName);
        await PrepareAsync("new");
        Assert.Equal("old", ReadAppImage());
        Assert.Equal("1.1.0", _installation.PreparedVersion);

        _installation.InstallPreparedUpdate(restart: false);

        Assert.Equal("new", ReadAppImage());
        Assert.True(File.GetUnixFileMode(_appImage.Path).HasFlag(UnixFileMode.UserExecute));
        Assert.Equal([FileName], Directory.GetFiles(_folder.Path).Select(Path.GetFileName));
        Assert.Empty(_locator.Starts);
    }

    [Fact]
    public async Task ARestart_WaitsForTheAppToExit()
    {
        await PrepareAsync("new");

        _installation.InstallPreparedUpdate(restart: true);

        Assert.Equal([$"{UpdaterPath} start --waitPid 4711 --rootDir {_appImage.Path}"], _locator.Starts);
    }

    [Fact]
    public async Task ARestart_WorksAfterAnotherWindowHasInstalledTheUpdate()
    {
        await PrepareAsync("new");
        File.Move(_appImage.GetHiddenSibling(".update"), _appImage.Path, overwrite: true);

        _installation.InstallPreparedUpdate(restart: true);

        Assert.Equal("new", ReadAppImage());
        Assert.Single(_locator.Starts);
    }

    [Fact]
    public async Task AnUpdate_FollowsAnAppImageThatMovedMeanwhile()
    {
        await PrepareAsync("new");
        var newPath = Path.Combine(Directory.CreateDirectory(_folder.Combine("bin")).FullName, "Test.App.AppImage");
        File.Move(_appImage.Path, newPath);
        _appImage.Path = newPath;

        _installation.InstallPreparedUpdate(restart: false);

        Assert.Equal("new", ReadAppImage());
        Assert.Equal([newPath], Directory.GetFiles(_folder.Path, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }));
    }

    [Fact]
    public async Task AnUpdate_DoesNotBringBackADeletedAppImage()
    {
        await PrepareAsync("new");
        File.Delete(_appImage.Path);

        _installation.InstallPreparedUpdate(restart: true);

        Assert.Empty(Directory.GetFiles(_folder.Path));
        Assert.Empty(_locator.Starts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>Not found</html>")]
    [InlineData("\u007FELF, but only a program")]
    public async Task AFileThatIsNoAppImage_IsRejected(string content)
    {
        await File.WriteAllTextAsync(_installation.UpdateDownloadPath, content, Token);

        await Assert.ThrowsAsync<InvalidDataException>(() => _installation.PrepareUpdateAsync(_installation.UpdateDownloadPath, "1.1.0", Token));

        Assert.Null(_installation.PreparedVersion);
        Assert.Throws<InvalidOperationException>(() => _installation.InstallPreparedUpdate(restart: false));
        Assert.Equal("old", File.ReadAllText(_appImage.Path));
    }

    private async Task PrepareAsync(string content)
    {
        await File.WriteAllTextAsync(_installation.UpdateDownloadPath, "\u007FELF\u0002\u0001\u0001\0AI\u0002" + content, Token);
        await _installation.PrepareUpdateAsync(_installation.UpdateDownloadPath, "1.1.0", Token);
    }

    private string ReadAppImage() => File.ReadAllText(_appImage.Path).Split("AI\u0002")[^1];

    private sealed class FakeLocator() : TestVelopackLocator("Test.App", "1.0.0", "/tmp", "/tmp/.mount_test/usr/bin", null, UpdaterPath, "linux-x64"), IProcessImpl
    {
        public List<string> Starts { get; } = [];

        public override IProcessImpl Process => this;

        uint IProcessImpl.GetCurrentProcessId() => 4711;

        void IProcessImpl.StartProcess(string exePath, IEnumerable<string> args, string workDir, bool showWindow) => Starts.Add(string.Join(' ', args.Prepend(exePath)));
    }
}
