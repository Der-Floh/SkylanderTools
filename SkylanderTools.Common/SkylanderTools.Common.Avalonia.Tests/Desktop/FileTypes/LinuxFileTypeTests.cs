using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Desktop;
using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Avalonia.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop.FileTypes;

public sealed class LinuxFileTypeTests : IDisposable
{
    private const string Entry = "[Desktop Entry]\nName=Test App\nExec=app %F\n";

    private readonly TemporaryFolder _folder = new();
    private readonly FakeAppSetup _setup = new();
    private readonly FakeSystemTools _tools = new();
    private readonly LinuxFileType _fileType;
    private readonly string _programPath;
    private readonly string _entryPath;

    public LinuxFileTypeTests()
    {
        _programPath = _folder.Combine("bin", "Test App.AppImage");
        _entryPath = _folder.Combine("data", "applications", "Test.App.desktop");
        Directory.CreateDirectory(Path.GetDirectoryName(_entryPath)!);
        File.WriteAllText(_entryPath, Entry);
        _fileType = new LinuxFileType(TestServices.App, _setup, new AppImage(_programPath, _folder.Combine("mount")),
            new UserFolders(_folder.Combine("bin"), _folder.Combine("data")), _tools, NullLogger<LinuxFileType>.Instance);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void OnlyAnInstalledApp_CanBeRegistered()
    {
        Assert.False(_fileType.IsSupported);

        _setup.Install();

        Assert.True(_fileType.IsSupported);
    }

    [Fact]
    public void Register_TellsTheDesktopAboutTheFilesAndTheirPictures()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "The paths of Windows are escaped.");

        _fileType.Register();

        Assert.True(_fileType.IsRegistered);
        var type = File.ReadAllText(_folder.Combine("data", "mime", "packages", "Test.App.xml"));
        Assert.Contains("<glob pattern=\"*.sky\"/>", type, StringComparison.Ordinal);
        Assert.Contains("<generic-icon name=\"application-x-skylanders-figure\"/>", type, StringComparison.Ordinal);
        Assert.Equal(Entry + "MimeType=application/x-skylanders-figure;\n", File.ReadAllText(_entryPath));
        Assert.Equal(
            ["[Thumbnailer Entry]", $"TryExec={_programPath}", $"Exec=\"{_programPath}\" --thumbnail %i %o %s", "MimeType=application/x-skylanders-figure;"],
            File.ReadAllLines(_folder.Combine("data", "thumbnailers", "Test.App.thumbnailer")));
        Assert.True(File.Exists(_folder.Combine("data", "icons", "hicolor", "256x256", "mimetypes", "application-x-skylanders-figure.png")));
        Assert.Equal([$"update-mime-database {_folder.Combine("data", "mime")}", $"update-desktop-database {_folder.Combine("data", "applications")}"], _tools.Runs);
    }

    [Fact]
    public void RegisteringAgain_OnlyRepairsWhatIsMissing()
    {
        _fileType.Register();
        _tools.Runs.Clear();

        _fileType.Register();
        Assert.Empty(_tools.Runs);

        File.WriteAllText(_entryPath, Entry);
        _fileType.Register();
        Assert.Equal(2, _tools.Runs.Count);
        Assert.Contains("MimeType=", File.ReadAllText(_entryPath), StringComparison.Ordinal);
    }

    [Fact]
    public void AnotherAppThatTheUserHasChosen_IsOnlyReplacedOnRequest()
    {
        _tools.Answers["xdg-mime query default application/x-skylanders-figure"] = "org.gnome.TextEditor.desktop";

        _fileType.Register();
        Assert.True(_fileType.IsOtherAppChosen);
        Assert.DoesNotContain(_tools.Runs, run => run.StartsWith("xdg-mime default", StringComparison.Ordinal));

        _fileType.Register(replacesOtherApp: true);
        Assert.Equal("xdg-mime default Test.App.desktop application/x-skylanders-figure", _tools.Runs[^1]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Test.App.desktop")]
    public void WithoutAnotherApp_ThisOneOpensTheFiles(string defaultEntry)
    {
        _tools.Answers["xdg-mime query default application/x-skylanders-figure"] = defaultEntry;

        Assert.False(_fileType.IsOtherAppChosen);
    }

    [Fact]
    public void Unregister_LeavesNothingButTheEntryBehind()
    {
        _fileType.Register();

        _fileType.Unregister();

        Assert.False(_fileType.IsRegistered);
        Assert.Equal([_entryPath], Directory.GetFiles(_folder.Combine("data"), "*", SearchOption.AllDirectories));
        Assert.Equal(Entry, File.ReadAllText(_entryPath));
    }

    [Fact]
    public void ADesktopWithoutTheTools_IsRegisteredAsWell()
    {
        _tools.AreMissing = true;

        _fileType.Register(replacesOtherApp: true);

        Assert.True(_fileType.IsRegistered);
        Assert.False(_fileType.IsOtherAppChosen);
    }
}
