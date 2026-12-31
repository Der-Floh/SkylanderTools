using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Platform.Storage;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Editor.Service.FigureFileServ;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class FigureFileServiceTests : IDisposable, IStorageService
{
    private static readonly byte[] Dump = [1, 2, 3];

    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FakeFileIconService _icons = new();
    private readonly FigureFileService _service;
    private FilePickerSaveOptions? _saveOptions;
    private IStorageFile? _pickedFile;

    public FigureFileServiceTests() => _service = new FigureFileService(this, _icons, TestFigures.Serializer, NullLogger<FigureFileService>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    Task<IReadOnlyList<IStorageFile>> IStorageService.PickFilesAsync(FilePickerOpenOptions options) => Task.FromResult<IReadOnlyList<IStorageFile>>([]);

    Task<IStorageFile?> IStorageService.PickSaveFileAsync(FilePickerSaveOptions options)
    {
        _saveOptions = options;
        return Task.FromResult(_pickedFile);
    }

    Task<IStorageFile?> IStorageService.GetFileAsync(string path) => Task.FromResult<IStorageFile?>(null);

    Task<string> IStorageService.GetDownloadsFolderAsync() => Task.FromResult(_folder);

    [Theory]
    [InlineData("spyro.sky", true)]
    [InlineData("SPYRO.SKY", true)]
    [InlineData("spyro.dmp", true)]
    [InlineData("spyro.png", false)]
    [InlineData("sky", false)]
    public void IsFigureFile_GoesByTheExtension(string fileName, bool expected)
        => Assert.Equal(expected, _service.IsFigureFile(fileName));

    [Fact]
    public async Task Save_OverwritesTheFileTheFigureCameFrom()
    {
        Directory.CreateDirectory(_folder);
        var location = new FigureLocation("spyro.sky", Path.Combine(_folder, "spyro.sky"), File: null);

        Assert.Same(location, await _service.SaveAsync(Dump, location, "ignored"));

        Assert.Equal(Dump, File.ReadAllBytes(location.LocalPath!));
    }

    [Fact]
    public async Task Save_OfANewFigure_NeverOverwritesAnotherFile()
    {
        var first = await _service.SaveAsync(Dump, location: null, "Déjà/Vu");
        var second = await _service.SaveAsync([4], location: null, "Déjà/Vu");

        Assert.Equal("Déjà_Vu.sky", first?.Name);
        Assert.Equal("Déjà_Vu (2).sky", second?.Name);
        Assert.Equal(Dump, File.ReadAllBytes(first!.LocalPath!));
    }

    [AvaloniaFact]
    public async Task EveryFigureFileOnDisk_ShowsItsFigure()
    {
        var figure = TestFigures.CreateDump(TestFigures.Spyro);
        var saved = await _service.SaveAsync(figure, location: null, "spyro");
        await _service.SaveAsync(Dump, location: null, "no figure");
        Assert.Equal([(saved!.LocalPath!, "Spyro")], _icons.Figures.Select(icon => (icon.Key, icon.Value)));

        _icons.Figures.Clear();
        await _service.SaveAsync(figure, saved, "ignored");
        Assert.Equal([saved.LocalPath!], _icons.Figures.Keys);

        _icons.Figures.Clear();
        var file = await new Window().StorageProvider.TryGetFileFromPathAsync(saved.LocalPath!);
        await _service.ReadAsync(file!);
        Assert.Equal([saved.LocalPath!], _icons.Figures.Keys);
    }

    [AvaloniaFact]
    public async Task Export_WritesToThePickedFileOnly()
    {
        Directory.CreateDirectory(_folder);
        var original = new FigureLocation("spyro.sky", Path.Combine(_folder, "spyro.sky"), File: null);
        var pickedPath = Path.Combine(_folder, "backup.sky");
        File.WriteAllText(pickedPath, "an older and longer file");
        _pickedFile = await new Window().StorageProvider.TryGetFileFromPathAsync(pickedPath);

        var copy = await _service.ExportAsync(Dump, original, "ignored");

        Assert.Equal(("spyro.sky", ".sky"), (_saveOptions?.SuggestedFileName, _saveOptions?.DefaultExtension));
        Assert.Equal(("backup.sky", pickedPath), (copy?.Name, copy?.LocalPath));
        Assert.Equal(Dump, File.ReadAllBytes(Assert.Single(Directory.GetFiles(_folder))));
    }

    [Fact]
    public async Task Export_OfANewFigure_SuggestsItsName_AndCanBeCancelled()
    {
        Assert.Null(await _service.ExportAsync(Dump, location: null, "Déjà/Vu"));

        Assert.Equal("Déjà_Vu.sky", _saveOptions?.SuggestedFileName);
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public async Task Read_OfAMissingFile_Fails()
        => await Assert.ThrowsAsync<FileNotFoundException>(() => _service.ReadAsync("missing.sky"));
}
