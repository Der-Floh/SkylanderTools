using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Desktop;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop;

public sealed class AppImageSetupTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly AppImage _appImage;
    private readonly AppImageSetup _setup;
    private readonly string _programPath;
    private readonly string _entryPath;
    private readonly string _iconPath;

    public AppImageSetupTests()
    {
        var content = Directory.CreateDirectory(_folder.Combine("mount")).FullName;
        File.WriteAllText(Path.Combine(content, "Test.App.png"), "icon");
        File.WriteAllText(Path.Combine(content, "Test.App.desktop"),
            "[Desktop Entry]\nType=Application\nName=Test App\nX-AppImage-Version=1.0.0\nComment=Test App 1.0.0\nIcon=Test.App\nExec=Test.App.Desktop\nStartupWMClass=Test.App\nCategories=Utility;\n");

        _appImage = new AppImage(_folder.Combine("Test.App-linux-x64.AppImage"), content);
        File.WriteAllText(_appImage.Path, "app");
        _setup = Create(_appImage);
        _programPath = _folder.Combine("bin", "Test.App.AppImage");
        _entryPath = _folder.Combine("data", "applications", "Test.App.desktop");
        _iconPath = _folder.Combine("data", "icons", "hicolor", "256x256", "apps", "Test.App.png");
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Install_MovesTheAppAndAddsItToTheMenu()
    {
        var downloadPath = _appImage.Path;
        Assert.Equal((true, false), (_setup.CanInstall, _setup.IsInstalled));

        _setup.Install();

        Assert.Equal((false, true), (_setup.CanInstall, _setup.IsInstalled));
        Assert.Equal(_programPath, _appImage.Path);
        Assert.Equal("app", File.ReadAllText(_programPath));
        Assert.Equal("icon", File.ReadAllText(_iconPath));
        Assert.False(File.Exists(downloadPath));
        Assert.Equal(
            ["[Desktop Entry]", "Type=Application", "Name=Test App", "StartupWMClass=Test.App", "Categories=Utility;", $"Exec=\"{Escape(_programPath, 4)}\" %F", $"TryExec={Escape(_programPath, 2)}", $"Icon={Escape(_iconPath, 2)}"],
            File.ReadAllLines(_entryPath));
    }

    [Fact]
    public void Install_ReplacesAnOlderCopyAndRestoresADeletedEntry()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_programPath)!);
        File.WriteAllText(_programPath, "older app");
        _setup.Install();
        Assert.Equal("app", File.ReadAllText(_programPath));

        File.Delete(_entryPath);
        Assert.Equal((true, false), (_setup.CanInstall, _setup.IsInstalled));
        _setup.Install();

        Assert.True(File.Exists(_entryPath));
        Assert.Equal("app", File.ReadAllText(_programPath));
    }

    [Fact]
    public void Uninstall_LeavesNothingBehind()
    {
        _setup.Install();
        Directory.Delete(_folder.Combine("data", "icons"), recursive: true);

        _setup.Uninstall();

        Assert.Equal((false, false), (_setup.CanInstall, _setup.IsInstalled));
        Assert.Empty(Directory.GetFiles(_folder.Combine("bin")));
        Assert.Empty(Directory.GetFiles(_folder.Combine("data"), "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void AHomeFolderBehindALink_IsKnownByItsRealPath()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Windows only lets admins create links.");
        var realHome = Directory.CreateDirectory(_folder.Combine("var", "home", "user")).FullName;
        Directory.CreateSymbolicLink(_folder.Combine("home"), Path.Combine("var", "home"));
        Directory.CreateSymbolicLink(_folder.Combine("users"), _folder.Combine("home"));

        Assert.Equal(Path.Combine(realHome, ".local", "bin"), UserFolders.ResolveLinks(_folder.Combine("home", "user", ".local", "bin")));
        Assert.Equal(realHome, UserFolders.ResolveLinks(_folder.Combine("users", "user")));
        Assert.Equal(realHome, UserFolders.ResolveLinks(realHome));
    }

    [Theory]
    [InlineData("Exec={0} %U")]
    [InlineData("Exec=\"{0}\"")]
    [InlineData("Exec=env DESKTOPINTEGRATION=1 {0}")]
    public void AnAppImageThatAnotherToolManages_IsLeftToIt(string command)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_entryPath)!);
        var otherEntryPath = _folder.Combine("data", "applications", "appimagekit_1234-Test_App.desktop");
        File.WriteAllText(otherEntryPath, "[Desktop Entry]\n" + string.Format(command, "/somewhere/else.AppImage"));
        Assert.True(_setup.CanInstall);

        File.WriteAllText(otherEntryPath, "[Desktop Entry]\n" + string.Format(command, _appImage.Path));
        Assert.Equal((false, false), (_setup.CanInstall, _setup.IsInstalled));
    }

    [Fact]
    public void ABrokenEntryOfAnotherApp_IsIgnored()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Windows only lets admins create links.");
        var folder = Directory.CreateDirectory(Path.GetDirectoryName(_entryPath)!).FullName;
        File.CreateSymbolicLink(Path.Combine(folder, "uninstalled.desktop"), _folder.Combine("gone.desktop"));

        Assert.True(_setup.CanInstall);
    }

    [Fact]
    public void TheEntry_EscapesUnusualPaths()
    {
        var entry = DesktopEntry.Create(["[Desktop Entry]", "Exec=app"], "/home/a \"b\"/50 % $x/`c`\\d.AppImage", "/icons/a b\\c.png", opensFiles: false);

        Assert.Equal("""
            [Desktop Entry]
            Exec="/home/a \\"b\\"/50 %% \\$x/\\`c\\`\\\\d.AppImage"
            TryExec=/home/a "b"/50 % $x/`c`\\d.AppImage
            Icon=/icons/a b\\c.png

            """.ReplaceLineEndings("\n"), entry);
    }

    private AppImageSetup Create(AppImage appImage)
        => new(TestServices.App with { OpensFiles = true }, appImage, new UserFolders(_folder.Combine("bin"), _folder.Combine("data")), NullLogger<AppImageSetup>.Instance);

    // Only the paths of Windows have backslashes, but the tests run there as well.
    private static string Escape(string path, int count) => path.Replace("\\", new string('\\', count));
}
