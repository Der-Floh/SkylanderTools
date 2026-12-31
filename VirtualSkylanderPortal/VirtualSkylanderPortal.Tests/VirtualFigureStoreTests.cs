using System.Buffers.Binary;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

using static VirtualSkylanderPortal.Tests.TestCatalog;

namespace VirtualSkylanderPortal.Tests;

public sealed class VirtualFigureStoreTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly FakeFileIconService _icons = new();
    private readonly FakeSettingsService _settings = new();
    private readonly SkyFileSerializer _serializer;
    private readonly VirtualFigureStore _store;

    public VirtualFigureStoreTests()
    {
        _serializer = _folder.Serializer;
        _store = _folder.CreateStore(string.Empty, _settings, _icons);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Prepare_CreatesAFileForEveryPlayableFigure()
    {
        var chips = Repository.Games
            .SelectMany(game => Figures.GetFigures(game.Game))
            .SelectMany(group => group.Variants)
            .Select(variant => _store.GetChips(variant.Entry!)[0])
            .ToList();

        Assert.NotEmpty(chips);
        Assert.All(chips, chip =>
        {
            var figure = _serializer.Deserialize(File.ReadAllBytes(_store.Prepare(chip)));
            Assert.Equal((chip.Entry.Id, chip.Entry.VariantNumber), (figure.CharacterId, figure.Variant));
        });
        Assert.Equal(chips.Count, _folder.GetFiles().Count());
        Assert.Equal(chips.Count, _icons.Files.Distinct().Count());

        Assert.Equal(chips.Count, _store.Refresh().Count);
        Assert.All(chips, chip => Assert.Equal([chip], _store.GetChips(chip.Entry)));
    }

    [Fact]
    public void Prepare_KeepsTheProgressOfAnExistingFile()
    {
        var path = Prepare(Bash);
        ChangeGold(path, 1234);

        Assert.Equal(1234, GetGold(Prepare(Bash)));
    }

    [Fact]
    public void AFile_IsFoundByItsContent()
    {
        var path = _folder.Put("My collection/Tech/dump_0004.sky", Bash);
        Assert.False(_store.HasFile(Bash));

        Assert.Equal([path], _store.Refresh());

        Assert.True(_store.HasFile(Bash));
        Assert.Equal([new FigureChip(Bash, path)], _store.GetChips(Bash));
        Assert.Equal(path, Prepare(Bash));
        Assert.Single(_folder.GetFiles());
    }

    [Fact]
    public void SeveralFiles_AreSortedByWhatTheyAreCalled()
    {
        foreach (var name in new[] { "Bash (R)", "Bash (10)", "Bash (2)", "Bash", "Bash (L)" })
            _folder.Put($"{name}.sky", Bash);

        _store.Refresh();

        Assert.Equal(["Bash", "Bash (2)", "Bash (L)", "Bash (R)", "Bash (10)"], _store.GetChips(Bash).Select(chip => Path.GetFileNameWithoutExtension(chip.File)));
    }

    [Fact]
    public void Refresh_TellsWhichFilesHaveChanged()
    {
        Assert.Empty(_store.Refresh());
        var (bash, warnado) = (_folder.Put("Bash.sky", Bash), _folder.Put("Warnado.sky", Warnado));
        Assert.Equal([bash, warnado], _store.Refresh().Order());
        Assert.Empty(_store.Refresh());

        ChangeGold(bash, 5);
        File.SetLastWriteTimeUtc(bash, DateTime.UtcNow.AddMinutes(1));
        File.Delete(warnado);
        Assert.Equal([bash, warnado], _store.Refresh().Order());
        Assert.False(_store.HasFile(Warnado));

        File.WriteAllBytes(bash, _folder.CreateDump(Warnado));
        File.SetLastWriteTimeUtc(bash, DateTime.UtcNow.AddMinutes(2));
        Assert.Equal([bash], _store.Refresh());
        Assert.Equal((false, true), (_store.HasFile(Bash), _store.HasFile(Warnado)));
    }

    [Fact]
    public void AFileThatIsNoFigure_IsLeftAlone()
    {
        var path = _store.GetChips(Bash)[0].File!;
        _folder.Put(Path.GetRelativePath(_folder.Path, path), new byte[100]);
        _store.Refresh();

        var other = Prepare(Bash);

        Assert.Equal("Bash (2).sky", Path.GetFileName(other));
        Assert.Equal((100, SkyFile.FileSize), (new FileInfo(path).Length, new FileInfo(other).Length));
    }

    [Fact]
    public void AnEmptyFile_IsNoFigure()
    {
        _folder.Put("Whirlwind.sky", new byte[SkyFile.FileSize]);

        _store.Refresh();

        Assert.False(_store.HasFile(Whirlwind));
    }

    [Fact]
    public void Prepare_EncryptsAFile_BecauseGamesWouldResetIt()
    {
        var figure = (SkylanderFile)_serializer.Deserialize(_folder.CreateDump(Bash));
        figure.Gold = 1234;
        var path = _folder.Put("Bash.sky", _serializer.Serialize(figure, SkyFileFormat.Plain));
        _store.Refresh();
        Assert.Equal(1234, ((SkylanderFile)_store.Read(_store.GetChips(Bash)[0])!).Gold);

        Assert.Equal(path, Prepare(Bash));

        Assert.Equal((SkyFileFormat.NFC, 1234), (_serializer.Deserialize(File.ReadAllBytes(path)).Format, GetGold(path)));
        Assert.Equal(["Bash.sky"], _folder.GetFiles());
    }

    [Fact]
    public void Prepare_RefusesAFileThatWasReplacedByAnotherFigure()
    {
        var chip = _store.GetChips(Bash)[0];
        var path = _store.Prepare(chip);
        File.WriteAllBytes(path, _folder.CreateDump(Warnado));

        Assert.Throws<IOException>(() => _store.Prepare(chip));

        Assert.Equal(_folder.CreateDump(Warnado), File.ReadAllBytes(path));
    }

    [Fact]
    public void Prepare_RefusesAnEntryWithoutId()
        => Assert.Throws<InvalidOperationException>(() => _store.Prepare(new FigureChip(new SkylanderEntry { BaseName = "Nobody" }, _folder.GetPath("Nobody.sky"))));

    [Fact]
    public void AFigureFromOutsideOfTheApp_HasNoFileHere()
    {
        var foreign = new FigureChip(Bash, File: null);

        Assert.Throws<ArgumentException>(() => _store.Prepare(foreign));
        Assert.Throws<ArgumentException>(() => _store.Delete(foreign));
    }

    [Fact]
    public void IsInUse_TellsWhetherAnEmulatorHasLoadedTheFile()
    {
        var chip = _store.GetChips(Bash)[0];
        Assert.False(_store.IsInUse(chip));

        var path = _store.Prepare(chip);
        Assert.False(_store.IsInUse(chip));

        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.True(_store.IsInUse(chip));
        Assert.False(_store.IsInUse(chip));
    }

    [Fact]
    public void AFileInUse_CanBeFoundAndRead()
    {
        var chip = _store.GetChips(Bash)[0];
        Assert.Null(_store.Read(chip));
        var path = _store.Prepare(chip);
        var figure = Assert.IsType<SkylanderFile>(_store.Read(chip));

        using var emulator = FakeVirtualPortal.Lock(path);
        figure.Gold = 1234;
        emulator.Write(_serializer.Serialize(figure));
        emulator.Flush();

        Assert.Equal(1234, Assert.IsType<SkylanderFile>(_store.Read(chip)).Gold);
        Assert.Equal(path, _store.Prepare(chip));
        Assert.Equal([path], _store.Refresh());
        Assert.True(_store.HasFile(Bash));
    }

    [Fact]
    public void Read_IgnoresAFileThatWasCutOff()
    {
        var chip = _store.GetChips(Bash)[0];
        File.WriteAllBytes(_store.Prepare(chip), new byte[100]);

        Assert.Null(_store.Read(chip));
    }

    [Fact]
    public void Add_CreatesTheNextFigureOfAKind()
    {
        var second = Assert.Single(_store.Add(Bash));
        _store.Refresh();
        var third = Assert.Single(_store.Add(Bash));
        _store.Refresh();

        Assert.Equal(["Bash.sky", "Bash (2).sky", "Bash (3).sky"], _store.GetChips(Bash).Select(chip => Path.GetFileName(chip.File)));
        Assert.Equal([second, third], _store.GetChips(Bash).Skip(1));
        Assert.Equal(3, _store.GetChips(Bash).Select(chip => GetSerialNumber(chip.File!)).Distinct().Count());
        Assert.All(_store.GetChips(Bash), chip => Assert.Equal(Bash, _serializer.Identify(File.ReadAllBytes(chip.File!))));
    }

    [Fact]
    public void Add_GivesBothHalvesTheSameNumber()
    {
        _store.Add(HootLoopBottom);

        var chips = _store.Add(HootLoopTop, HootLoopBottom);

        Assert.Equal([(HootLoopTop, "(3)"), (HootLoopBottom, "(3)")], chips.Select(chip => ((SkylanderEntry)chip.Entry, chip.Suffix)));
        Assert.All(chips, chip => Assert.True(File.Exists(chip.File)));
    }

    [Fact]
    public void Delete_OnlyRemovesThatFile()
    {
        var chip = Assert.Single(_store.Add(Bash));

        _store.Delete(chip);
        _store.Refresh();

        Assert.Equal(["Bash.sky"], _store.GetChips(Bash).Select(chip => Path.GetFileName(chip.File)));
    }

    [Theory]
    [InlineData("Bash.sky", "Bash.sky")]
    [InlineData("0x04 - Kids.sky", "Bash (0x04 - Kids).sky")]
    [InlineData("Bash (L).sky", "Bash (L).sky")]
    public void Import_PutsAFileWhereItBelongs(string name, string expected)
    {
        var dump = _folder.CreateDump(Bash, gold: 5);

        Assert.Equal(ImportResult.Added, _store.Import(dump, name));
        Assert.Equal(ImportResult.AlreadyThere, _store.Import(dump, name));

        var path = Path.Combine(Path.GetDirectoryName(Bash.SkyFilePath)!, expected);
        Assert.Equal([path], _folder.GetFiles());
        Assert.Equal(dump, File.ReadAllBytes(_folder.GetPath(path)));
    }

    [Fact]
    public void Import_NeverReplacesAFile()
    {
        foreach (var gold in new ushort[] { 1, 2, 3, 2 })
            _store.Import(_folder.CreateDump(Bash, gold), "Bash.sky");
        _store.Refresh();

        Assert.Equal([("Bash.sky", 1), ("Bash (2).sky", 2), ("Bash (3).sky", 3)], _store.GetChips(Bash).Select(chip => (Path.GetFileName(chip.File)!, GetGold(chip.File!))));
    }

    [Theory]
    [InlineData("TH right.sky", ImportResult.AlreadyThere)]
    [InlineData("Trigger Happy (th RIGHT).sky", ImportResult.AlreadyThere)]
    [InlineData("Trigger Happy.sky", ImportResult.Added)]
    [InlineData("Trigger Happy (Ben).sky", ImportResult.Added)]
    public void Import_KnowsAFileWithTheSameNameAndContentAnywhereInTheFolder(string name, ImportResult expected)
    {
        var figure = _serializer.Deserialize(_folder.CreateDump(Find(19), gold: 5));
        _folder.Put("My own/TH right.sky", _serializer.Serialize(figure, SkyFileFormat.Plain));
        _store.Refresh();

        Assert.Equal(expected, _store.Import(_folder.CreateDump(Find(19), gold: 5), name));
    }

    [Fact]
    public void Import_PutsAFileNextToADamagedOne()
    {
        _folder.Put(Bash.SkyFilePath, new byte[10]);
        _folder.Put(Bash.SkyFilePath.Replace(".sky", " (2).sky", StringComparison.Ordinal), Enumerable.Repeat((byte)0xAB, SkyFile.FileSize).ToArray());

        Assert.Equal(ImportResult.Added, _store.Import(_folder.CreateDump(Bash, gold: 5), "Bash.sky"));

        Assert.Equal(5, GetGold(_folder.GetPath(Bash.SkyFilePath.Replace(".sky", " (3).sky", StringComparison.Ordinal))));
    }

    [Fact]
    public void Import_RefusesWhatIsNoFigure()
    {
        var unknown = _folder.CreateDump(Bash);
        BinaryPrimitives.WriteUInt16LittleEndian(unknown.AsSpan(0x10), 9999);

        Assert.All([new byte[SkyFile.FileSize], new byte[100], unknown], dump => Assert.Equal(ImportResult.Unknown, _store.Import(dump, "Bash.sky")));

        Assert.False(Directory.Exists(_folder.Path));
    }

    [Fact]
    public void Import_EncryptsAFile()
    {
        var figure = (SkylanderFile)_serializer.Deserialize(_folder.CreateDump(Bash, gold: 5));

        var plain = _serializer.Serialize(figure, SkyFileFormat.Plain);
        Assert.Equal(ImportResult.Added, _store.Import(plain, "Bash.sky"));
        Assert.Equal(ImportResult.AlreadyThere, _store.Import(plain, "Bash.sky"));
        _store.Refresh();

        var imported = (SkylanderFile)_serializer.Deserialize(File.ReadAllBytes(Assert.Single(_store.GetChips(Bash)).File!));
        Assert.Equal((SkyFileFormat.NFC, true, 5), (imported.Format, imported.IsChecksumValid, imported.Gold));
    }

    [Fact]
    public void TheFolderOfTheUser_TakesThePlaceOfTheOther()
    {
        Prepare(Bash);
        _store.Refresh();
        var own = Directory.CreateDirectory(_folder.GetPath("Own")).FullName;

        _settings.Current.Figures.Folder = own;
        Assert.Equal(own, _store.Folder);
        _store.Refresh();
        Assert.False(_store.HasFile(Bash));

        Assert.StartsWith(own, Prepare(Bash), StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingFolderOfTheUser_IsNotCreatedAgain()
    {
        _settings.Current.Figures.Folder = _folder.GetPath("Drive/Figures");

        Assert.Empty(_store.Refresh());
        var exception = Assert.Throws<DirectoryNotFoundException>(() => Prepare(Bash));

        Assert.Contains("isn't there", exception.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(_folder.Path));
    }

    [Fact]
    public void DefaultFolder_IsAbsolute() => Assert.True(Path.IsPathRooted(VirtualFigureStoreOptions.Default.Folder));

    private string Prepare(SkyObjectEntry entry) => _store.Prepare(_store.GetChips(entry)[0]);

    private void ChangeGold(string path, ushort gold)
    {
        var figure = (SkylanderFile)_serializer.Deserialize(File.ReadAllBytes(path));
        figure.Gold = gold;
        File.WriteAllBytes(path, _serializer.Serialize(figure));
    }

    private int GetGold(string path) => ((SkylanderFile)_serializer.Deserialize(File.ReadAllBytes(path))).Gold;

    private static ushort GetSerialNumber(string path) => BinaryPrimitives.ReadUInt16LittleEndian(File.ReadAllBytes(path));
}
