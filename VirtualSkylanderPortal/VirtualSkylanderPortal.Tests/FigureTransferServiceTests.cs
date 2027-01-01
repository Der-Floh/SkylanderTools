using System.IO.Compression;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.FigureTransferServ;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

using static VirtualSkylanderPortal.Tests.TestCatalog;

namespace VirtualSkylanderPortal.Tests;

public sealed class FigureTransferServiceTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly VirtualFigureStore _store;
    private readonly FigureTransferService _transfer;

    public FigureTransferServiceTests()
    {
        _store = _folder.CreateStore("App");
        _transfer = new FigureTransferService(_store, NullLogger<FigureTransferService>.Instance);
        Directory.CreateDirectory(_folder.GetPath("Zips"));
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Export_PacksEveryFigureWithItsFolders()
    {
        _store.Prepare(_store.GetChips(Bash)[0]);
        _folder.Put("App/My own/Warnado (L).sky", Warnado, gold: 5);
        _folder.Put("App/notes.txt", [1, 2, 3]);

        var export = await _transfer.ExportAsync(_folder.GetPath("Zips"));

        Assert.Matches(@"^Skylander figures \d{4}-\d{2}-\d{2}\.zip$", Path.GetFileName(export!.Path));
        Assert.Equal((2, _folder.GetPath("Zips")), (export.FileCount, Path.GetDirectoryName(export.Path)));
        using var zip = ZipFile.OpenRead(export.Path);
        Assert.Equal([Bash.SkyFilePath.Replace('\\', '/'), "My own/Warnado (L).sky"], zip.Entries.Select(entry => entry.FullName).Order(StringComparer.Ordinal).OrderByDescending(name => name.Contains("Bash", StringComparison.Ordinal)));
        Assert.All(zip.Entries, entry => Assert.Equal(SkyFile.FileSize, entry.Length));
    }

    [Fact]
    public async Task Export_WorksWhileAnEmulatorHasLoadedAFigure()
    {
        using var emulator = FakeVirtualPortal.Lock(_store.Prepare(_store.GetChips(Bash)[0]));

        Assert.Equal(1, (await _transfer.ExportAsync(_folder.GetPath("Zips")))?.FileCount);
    }

    [Fact]
    public async Task Export_KeepsEarlierZipFiles()
    {
        _store.Prepare(_store.GetChips(Bash)[0]);

        var first = await _transfer.ExportAsync(_folder.GetPath("Zips"));
        var second = await _transfer.ExportAsync(_folder.GetPath("Zips"));

        Assert.Equal(first!.Path.Replace(".zip", " (2).zip", StringComparison.Ordinal), second!.Path);
        Assert.Equal(2, _folder.GetFiles("Zips").Count());
    }

    [Fact]
    public async Task Export_WithoutFigures_CreatesNoFile()
    {
        Assert.Null(await _transfer.ExportAsync(_folder.GetPath("Zips")));

        Assert.Empty(_folder.GetFiles("Zips"));
    }

    [Fact]
    public async Task Export_ToAMissingFolder_Fails()
    {
        _store.Prepare(_store.GetChips(Bash)[0]);

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => _transfer.ExportAsync(_folder.GetPath("Missing")));

        Assert.False(Directory.Exists(_folder.GetPath("Missing")));
    }

    [Fact]
    public async Task Import_FindsFiguresInAllSubfolders()
    {
        _folder.Put("Collection/Bash.sky", Bash);
        _folder.Put("Collection/Tech/old/Trigger Happy (L).SKY", Find(19), gold: 7);
        _folder.Put("Collection/SWAP/dump1.sky", HootLoopTop);
        _folder.Put("Collection/broken.sky", new byte[10]);
        _folder.Put("Collection/empty.sky", new byte[SkyFile.FileSize]);
        _folder.Put("Collection/readme.txt", [1]);

        Assert.Equal(new ImportSummary(AddedCount: 3, KnownCount: 0, UnknownCount: 2), await _transfer.ImportAsync(_folder.GetPath("Collection")));
        Assert.Equal(new ImportSummary(AddedCount: 0, KnownCount: 3, UnknownCount: 2), await _transfer.ImportAsync(_folder.GetPath("Collection")));

        Assert.Equal(
            new[] { GetPath(Bash), GetPath(Find(19), "(L)"), GetPath(HootLoopTop, "(dump1)") }.Order(StringComparer.Ordinal),
            _folder.GetFiles("App"));
        Assert.Equal(6, _folder.GetFiles("Collection").Count());
    }

    [Fact]
    public async Task Import_KeepsBothStatesOfAFigure()
    {
        _folder.Put("App/Bash.sky", Bash, gold: 1);
        File.Move(_folder.GetPath("App/Bash.sky"), _store.Prepare(_store.GetChips(Bash)[0]), overwrite: true);
        _folder.Put("Backup/Bash.sky", Bash, gold: 2);

        Assert.Equal(1, (await _transfer.ImportAsync(_folder.GetPath("Backup"))).AddedCount);

        Assert.Equal(new[] { GetPath(Bash), GetPath(Bash, number: 2) }.Order(StringComparer.Ordinal), _folder.GetFiles("App"));
        Assert.Equal(_folder.CreateDump(Bash, gold: 1), File.ReadAllBytes(_folder.GetPath(Path.Combine("App", GetPath(Bash)))));
    }

    [Fact]
    public async Task AnExport_CanBeImportedAsItIs()
    {
        _store.Prepare(_store.GetChips(Bash)[0]);
        _store.Add(HootLoopTop, HootLoopBottom);
        await _transfer.ExportAsync(_folder.GetPath("Zips"));
        _folder.Put("Zips/damaged.zip", [1, 2, 3]);
        var other = new FigureTransferService(_folder.CreateStore("Other"), NullLogger<FigureTransferService>.Instance);

        Assert.Equal(new ImportSummary(AddedCount: 5, KnownCount: 0, UnknownCount: 0), await other.ImportAsync(_folder.GetPath("Zips")));

        Assert.Equal(_folder.GetFiles("App"), _folder.GetFiles("Other"));
        Assert.All(_folder.GetFiles("App"), file => Assert.Equal(File.ReadAllBytes(_folder.GetPath($"App/{file}")), File.ReadAllBytes(_folder.GetPath($"Other/{file}"))));
    }

    [Fact]
    public async Task AnExport_ComesBackWithoutDoubles_EvenIfFilesHaveTheirOwnNamesAndFolders()
    {
        _store.Prepare(_store.GetChips(Bash)[0]);
        _folder.Put("App/Anna/Bash.sky", Bash, gold: 5);
        _folder.Put("App/My own/TH right.sky", Find(19), gold: 7);
        await _transfer.ExportAsync(_folder.GetPath("Zips"));
        var files = _folder.GetFiles("App").ToList();
        _store.Refresh();

        Assert.Equal(new ImportSummary(AddedCount: 0, KnownCount: 3, UnknownCount: 0), await _transfer.ImportAsync(_folder.GetPath("Zips")));

        Assert.Equal(files, _folder.GetFiles("App"));
    }

    [Fact]
    public async Task Copy_TakesTheFiguresAlongAsTheyAre()
    {
        using var emulator = FakeVirtualPortal.Lock(_store.Prepare(_store.GetChips(Bash)[0]));
        _folder.Put("App/Anna/TH right.sky", Find(19), gold: 7);
        await _transfer.ExportAsync(_folder.GetPath("App"));
        var other = new FigureTransferService(_folder.CreateStore("Other"), NullLogger<FigureTransferService>.Instance);

        Assert.Equal(2, await other.CopyAsync(_folder.GetPath("App")));

        Assert.Equal(new[] { Bash.SkyFilePath, Path.Combine("Anna", "TH right.sky") }.Order(StringComparer.Ordinal), _folder.GetFiles("Other"));
        Assert.Equal(_folder.CreateDump(Find(19), gold: 7), File.ReadAllBytes(_folder.GetPath("Other/Anna/TH right.sky")));
        Assert.Equal(3, _folder.GetFiles("App").Count());
    }

    [Fact]
    public async Task Import_OfTheOwnFolder_ChangesNothing()
    {
        _store.Add(Bash);

        Assert.Equal(new ImportSummary(AddedCount: 0, KnownCount: 2, UnknownCount: 0), await _transfer.ImportAsync(_folder.Path));

        Assert.Equal(2, _folder.GetFiles("App").Count());
    }

    private static string GetPath(SkyObjectEntry entry, string? suffix = null, int number = 1) => FigureFileName.GetPath(entry, suffix, number);
}
