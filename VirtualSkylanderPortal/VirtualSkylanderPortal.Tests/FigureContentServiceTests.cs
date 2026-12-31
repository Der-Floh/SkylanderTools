using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

using static VirtualSkylanderPortal.Tests.TestCatalog;

namespace VirtualSkylanderPortal.Tests;

public sealed class FigureContentServiceTests
{
    private readonly FakeFigureStore _store = new FakeVirtualPortal().Store;
    private readonly IFigureContentService _contents;
    private int _changes;

    public FigureContentServiceTests()
    {
        _contents = CreateContents(_store);
        _contents.Changed += () => _changes++;
    }

    [Fact]
    public void ATrap_HoldsItsVillain()
    {
        _store.Save<TrapFile>(DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);

        Assert.Equal(new FigureProgress(new FigureContent("The Gulper", "Villain 9")), _contents.Get(DraftyDecanter));
    }

    [Fact]
    public void ACreationCrystal_HoldsItsImaginator()
    {
        _store.Save<CreationCrystalFile>(AirCrystalAngel, crystal =>
        {
            (crystal.Nickname, crystal.Experience) = ("Stormfeather", ImaginatorLevels.GetExperience(15));
            crystal.Appearance[CyosField.Head] = 68;
        });

        Assert.Equal(new FigureProgress(new FigureContent("Stormfeather", "Head 68", "Air · Level 15")), _contents.Get(AirCrystalAngel));
    }

    [Theory]
    [InlineData(CyosField.BattleClass, 3, "Quickshot")]
    [InlineData(CyosField.Head, 68, "Imaginator")]
    public void AnImaginatorWithoutAName_IsCalledLikeItsBattleClass(CyosField part, int value, string expected)
    {
        _store.Save<CreationCrystalFile>(AirCrystalAngel, crystal => crystal.Appearance[part] = value);

        Assert.Equal((expected, "Air · Level 1"), (GetContent(AirCrystalAngel)?.Name, GetContent(AirCrystalAngel)?.Details));
    }

    [Fact]
    public void SkylandersAndVehicles_HaveALevel()
    {
        _store.Save<SkylanderFile>(Bash, bash => bash.Experience = SkylanderLevels.GetExperience(7));
        _store.Save<SkylanderFile>(HootLoopTop, top => top.Experience = SkylanderLevels.GetExperience(12));
        _store.Save<VehicleFile>(HotStreak, vehicle => vehicle.Experience = 0);

        Assert.Equal([new FigureProgress(Level: 7), new FigureProgress(Level: 12), new FigureProgress(Level: 1)], new[] { Bash, HootLoopTop, HotStreak }.Select(_contents.Get));
    }

    [Fact]
    public void NewFiguresAndOtherKinds_HoldNobody()
    {
        _store.Save<TrapFile>(DraftyDecanter, _ => { });
        _store.Save<CreationCrystalFile>(AirCrystalAngel, _ => { });
        _store.Save<SkylanderFile>(HootLoopBottom, bottom => bottom.Experience = SkylanderLevels.GetExperience(12));
        _store.Save<ItemFile>(AnvilRain, _ => { });

        Assert.All([DraftyDecanter, AirCrystalAngel, HootLoopBottom, AnvilRain], entry => Assert.Equal(new FigureProgress(), _contents.Get(entry)));
    }

    [Fact]
    public void AFigureThatWasNeverUsed_HasNoProgress()
    {
        Assert.All([DraftyDecanter, AirCrystalLantern, Bash, AnvilRain], entry => Assert.Null(_contents.Get(entry)));

        _store.GetOrCreateFile(Bash);
        _contents.Refresh([Bash]);

        Assert.Equal((new FigureProgress(Level: 1), 1), (_contents.Get(Bash), _changes));
    }

    [Fact]
    public void Refresh_TellsWhenSomebodyElseIsInside()
    {
        SkyObjectEntry[] entries = [DraftyDecanter, AirCrystalAngel, Bash];
        Assert.All(entries, entry => Assert.NotNull(_store.GetOrCreateFile(entry)));
        Assert.All(entries, entry => Assert.Null(GetContent(entry)));
        _contents.Refresh(entries);
        Assert.Equal(0, _changes);

        _store.Save<TrapFile>(DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        _store.Save<CreationCrystalFile>(AirCrystalAngel, crystal => crystal.Nickname = "Stormfeather");
        Assert.Null(GetContent(DraftyDecanter));
        _contents.Refresh(entries);
        Assert.Equal(("The Gulper", "Stormfeather", 1), (GetContent(DraftyDecanter)?.Name, GetContent(AirCrystalAngel)?.Name, _changes));

        _store.Save<TrapFile>(DraftyDecanter, trap => trap.ActiveVillain.Hat = 5);
        _contents.Refresh(entries);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void AFileThatCantBeRead_ChangesNothing()
    {
        _store.Save<TrapFile>(DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        Assert.NotNull(_contents.Get(DraftyDecanter));

        _store.Broken = DraftyDecanter;
        _contents.Refresh([DraftyDecanter]);
        Assert.Equal(("The Gulper", 0), (GetContent(DraftyDecanter)?.Name, _changes));

        _store.Broken = AirCrystalAngel;
        Assert.Null(_contents.Get(AirCrystalAngel));
    }

    private FigureContent? GetContent(SkyObjectEntry entry) => _contents.Get(entry)?.Content;
}
