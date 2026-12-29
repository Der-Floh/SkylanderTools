using Avalonia.Platform.Storage;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Editor.Service.FigureFileServ;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class FigureFileServiceTests : IDisposable, IStorageService
{
    private static readonly byte[] Dump = [1, 2, 3];

    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FigureFileService _service;

    public FigureFileServiceTests() => _service = new FigureFileService(this, NullLogger<FigureFileService>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    Task<IReadOnlyList<IStorageFile>> IStorageService.PickFilesAsync(FilePickerOpenOptions options) => Task.FromResult<IReadOnlyList<IStorageFile>>([]);

    Task<IStorageFile?> IStorageService.PickSaveFileAsync(FilePickerSaveOptions options) => Task.FromResult<IStorageFile?>(null);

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

    [Fact]
    public async Task Read_OfAMissingFile_Fails()
        => await Assert.ThrowsAsync<FileNotFoundException>(() => _service.ReadAsync("missing.sky"));
}
