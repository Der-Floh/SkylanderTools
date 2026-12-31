using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Service.FigureStoreServ;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public sealed class VirtualFigureStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly SkyFileSerializer _serializer = new(TestCatalog.Repository);
    private readonly FakeFileIconService _icons = new();
    private readonly VirtualFigureStore _store;

    public VirtualFigureStoreTests()
        => _store = new VirtualFigureStore(
            new VirtualFigureStoreOptions(_folder),
            new SkyFileFactory(_serializer),
            _serializer,
            _icons,
            NullLogger<VirtualFigureStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void GetOrCreateFile_CreatesAFileForEveryPlayableFigure()
    {
        var entries = TestCatalog.Repository.Games
            .SelectMany(game => TestCatalog.Figures.GetFigures(game.Game))
            .SelectMany(group => group.Variants)
            .Select(variant => variant.Entry!)
            .ToList();

        Assert.NotEmpty(entries);
        Assert.All(entries, entry =>
        {
            var figure = _serializer.Deserialize(File.ReadAllBytes(_store.GetOrCreateFile(entry)));
            Assert.Equal((entry.Id, entry.VariantNumber), (figure.CharacterId, figure.Variant));
        });
        Assert.Equal(entries.Count, Directory.GetFiles(_folder, "*", SearchOption.AllDirectories).Length);
        Assert.Equal(entries.Count, _icons.Files.Distinct().Count());
    }

    [Fact]
    public void GetOrCreateFile_KeepsTheProgressOfAnExistingFile()
    {
        var path = _store.GetOrCreateFile(TestCatalog.Bash);
        var figure = Assert.IsType<SkylanderFile>(_serializer.Deserialize(File.ReadAllBytes(path)));
        figure.Gold = 1234;
        File.WriteAllBytes(path, _serializer.Serialize(figure));

        var again = Assert.IsType<SkylanderFile>(_serializer.Deserialize(File.ReadAllBytes(_store.GetOrCreateFile(TestCatalog.Bash))));

        Assert.Equal(1234, again.Gold);
    }

    [Fact]
    public void GetOrCreateFile_ReplacesAFileThatWasCutOff()
    {
        var path = _store.GetOrCreateFile(TestCatalog.Bash);
        File.WriteAllBytes(path, new byte[100]);

        Assert.Equal(SkyFile.FileSize, new FileInfo(_store.GetOrCreateFile(TestCatalog.Bash)).Length);
    }

    [Fact]
    public void IsInUse_TellsWhetherAnEmulatorHasLoadedTheFile()
    {
        Assert.False(_store.IsInUse(TestCatalog.Bash));

        var path = _store.GetOrCreateFile(TestCatalog.Bash);
        Assert.False(_store.IsInUse(TestCatalog.Bash));

        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.True(_store.IsInUse(TestCatalog.Bash));
        Assert.False(_store.IsInUse(TestCatalog.Bash));
    }

    [Fact]
    public void Read_WorksWhileAnEmulatorWritesToTheFile()
    {
        Assert.Null(_store.Read(TestCatalog.Bash));
        var path = _store.GetOrCreateFile(TestCatalog.Bash);
        var figure = Assert.IsType<SkylanderFile>(_store.Read(TestCatalog.Bash));

        // RPCS3 lets others read on Windows, and takes the only lock there is on Linux.
        using var emulator = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, OperatingSystem.IsWindows() ? FileShare.Read | FileShare.Delete : FileShare.None);
        figure.Gold = 1234;
        emulator.Write(_serializer.Serialize(figure));
        emulator.Flush();

        Assert.Equal(1234, Assert.IsType<SkylanderFile>(_store.Read(TestCatalog.Bash)).Gold);
    }

    [Fact]
    public void Read_IgnoresAFileThatWasCutOff()
    {
        File.WriteAllBytes(_store.GetOrCreateFile(TestCatalog.Bash), new byte[100]);

        Assert.Null(_store.Read(TestCatalog.Bash));
    }

    [Fact]
    public void DefaultFolder_IsAbsolute() => Assert.True(Path.IsPathRooted(VirtualFigureStoreOptions.Default.Folder));

    [Fact]
    public void GetOrCreateFile_RefusesAnEntryWithoutId()
        => Assert.Throws<InvalidOperationException>(() => _store.GetOrCreateFile(new SkylanderEntry { BaseName = "Nobody" }));
}
