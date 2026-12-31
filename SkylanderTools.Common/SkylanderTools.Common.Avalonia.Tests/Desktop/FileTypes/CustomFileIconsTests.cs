using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using SkiaSharp;

using SkylanderTools.Common.Avalonia.Desktop;
using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Avalonia.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop.FileTypes;

[SupportedOSPlatform("linux")]
public sealed class CustomFileIconsTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly FakeSystemTools _tools = new();
    private readonly FakeFileTypeService _fileType = new();
    private readonly string _figureFolder;
    private readonly string _iconFolder;

    public CustomFileIconsTests()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Only the desktops of Linux need this.");
        _figureFolder = Directory.CreateDirectory(_folder.Combine("My figures")).FullName;
        _iconFolder = _folder.Combine("data", "Test.App", "icons");
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task AFile_ShowsItsFigure()
    {
        var path = Write("A Spyro.sky", FigureFiles.Spyro);

        await Create().ShowAsync(path);

        Assert.Equal([$"gio list -a metadata::custom-icon {_figureFolder}", SetIcon(path, "16_0x0000.png")], _tools.Runs);
        using var picture = SKBitmap.Decode(Assert.Single(Directory.GetFiles(_iconFolder)));
        Assert.Equal(256, picture.Width);
    }

    [Fact]
    public async Task TheFilesBesideIt_ShowTheirFiguresAsWell()
    {
        var path = Write("Spyro.sky", FigureFiles.Spyro);
        var copy = Write("Copy of Spyro.sky", FigureFiles.Spyro);
        var other = Write("Whirlwind.sky", FigureFiles.Whirlwind);
        Write("Unknown.sky", FigureFiles.Unknown);
        File.WriteAllText(Path.Combine(_figureFolder, "Notes.sky"), "Not a figure");
        File.WriteAllBytes(Path.Combine(_figureFolder, "Spyro.bak"), FigureFiles.Create(FigureFiles.Spyro));

        await Create().ShowAsync(path);

        Assert.Equal(SetIcon(path, "16_0x0000.png"), _tools.Runs[1]);
        Assert.Equal([SetIcon(copy, "16_0x0000.png"), SetIcon(path, "16_0x0000.png"), SetIcon(other, "0_0x0000.png")], _tools.Runs.Skip(1).Order());
        Assert.Equal(2, Directory.GetFiles(_iconFolder).Length);
    }

    [Fact]
    public async Task IconsThatFilesAlreadyHave_AreKept()
    {
        var path = Write("Spyro.sky", FigureFiles.Spyro);
        Write("Whirlwind.sky", FigureFiles.Whirlwind);
        ListIcons(("Spyro.sky", IconUrl("16_0x0000.png")), ("Whirlwind.sky", "file:///home/test/tornado.png"));

        await Create().ShowAsync(path);

        Assert.Single(_tools.Runs);
        Assert.False(Directory.Exists(_iconFolder));
    }

    [Fact]
    public async Task AFileWithAnotherFigureThanBefore_ShowsTheNewOne()
    {
        var path = Write("My favourite.sky", FigureFiles.Whirlwind);
        ListIcons(("My favourite.sky", IconUrl("16_0x0000.png")));

        await Create().ShowAsync(path);

        Assert.Equal(SetIcon(path, "0_0x0000.png"), _tools.Runs[^1]);
    }

    [Fact]
    public async Task AnIconThatTheUserHasChosen_IsKept()
    {
        var path = Write("Spyro.sky", FigureFiles.Spyro);
        ListIcons(("Spyro.sky", "file:///home/test/dragon.png"));

        await Create().ShowAsync(path);

        Assert.Single(_tools.Runs);
    }

    [Fact]
    public async Task ShowingAFigure_DoesNotChangeItsFile()
    {
        var path = Write("Spyro.sky", FigureFiles.Spyro);
        var written = new DateTime(2012, 10, 21, 8, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, written);
        File.SetUnixFileMode(path, UnixFileMode.UserRead);

        await Create().ShowAsync(path);

        Assert.Equal((written, UnixFileMode.UserRead), (File.GetLastWriteTimeUtc(path), File.GetUnixFileMode(path)));
        Assert.Equal(FigureFiles.Create(FigureFiles.Spyro), File.ReadAllBytes(path));
    }

    [Fact]
    public async Task AFileThatIsGone_IsNoProblem()
    {
        await Create().ShowAsync(Path.Combine(_figureFolder, "Gone.sky"));
        await Create().ShowAsync(_folder.Combine("Gone", "Gone.sky"));

        Assert.DoesNotContain(_tools.Runs, run => run.StartsWith("gio set", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    [InlineData(false, false, true)]
    public async Task AnAppThatOpensTheFiles_OnlyTouchesThemWhileItIsRegistered(bool opensFiles, bool isRegistered, bool isTouched)
    {
        if (isRegistered)
            _fileType.Register();

        await Create(opensFiles).ShowAsync(Write("Spyro.sky", FigureFiles.Spyro));

        Assert.Equal(isTouched, _tools.Runs.Count > 0);
    }

    private CustomFileIcons Create(bool opensFiles = false) => new(
        TestServices.App with { OpensFiles = opensFiles },
        FigureFiles.Pictures,
        new UserFolders(_folder.Combine("bin"), _folder.Combine("data")),
        _fileType, _tools, NullLogger<CustomFileIcons>.Instance);

    private string Write(string name, ushort characterId)
    {
        var path = Path.Combine(_figureFolder, name);
        File.WriteAllBytes(path, FigureFiles.Create(characterId));
        return path;
    }

    private string IconUrl(string name) => new Uri(Path.Combine(_iconFolder, name)).AbsoluteUri;

    private string SetIcon(string path, string name) => $"gio set {path} metadata::custom-icon {IconUrl(name)}";

    private void ListIcons(params IEnumerable<(string File, string Icon)> icons)
        => _tools.Answers[$"gio list -a metadata::custom-icon {_figureFolder}"] =
            string.Join('\n', icons.Select(icon => $"{icon.File}\t1024\t(regular)\tmetadata::custom-icon={icon.Icon}").Prepend("Without.sky\t1024\t(regular)"));
}
