using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

using static VirtualSkylanderPortal.Tests.Fakes.FakeFigureStore;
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

        Assert.Equal(new FigureProgress(new FigureContent("The Gulper", "Villain 9")), Get(DraftyDecanter));
    }

    [Fact]
    public void ACreationCrystal_HoldsItsImaginator()
    {
        _store.Save<CreationCrystalFile>(AirCrystalAngel, crystal =>
        {
            (crystal.Nickname, crystal.Experience) = ("Stormfeather", ImaginatorLevels.GetExperience(15));
            crystal.Appearance[CyosField.Head] = 68;
        });

        Assert.Equal(new FigureProgress(new FigureContent("Stormfeather", "Head 68", "Air · Level 15")), Get(AirCrystalAngel));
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

        Assert.Equal([new FigureProgress(Level: 7), new FigureProgress(Level: 12), new FigureProgress(Level: 1)], new[] { Bash, HootLoopTop, HotStreak }.Select(Get));
    }

    [Fact]
    public void NewFiguresAndOtherKinds_HoldNobody()
    {
        _store.Save<TrapFile>(DraftyDecanter, _ => { });
        _store.Save<CreationCrystalFile>(AirCrystalAngel, _ => { });
        _store.Save<SkylanderFile>(HootLoopBottom, bottom => bottom.Experience = SkylanderLevels.GetExperience(12));
        _store.Save<ItemFile>(AnvilRain, _ => { });

        Assert.All([DraftyDecanter, AirCrystalAngel, HootLoopBottom, AnvilRain], entry => Assert.Equal(new FigureProgress(), Get(entry)));
    }

    [Fact]
    public void AFigureThatWasNeverUsed_HasNoProgress()
    {
        Assert.All([DraftyDecanter, AirCrystalLantern, Bash, AnvilRain], entry => Assert.Null(Get(entry)));

        _store.Prepare(GetChip(Bash));
        _contents.Refresh([GetChip(Bash)]);

        Assert.Equal((new FigureProgress(Level: 1), 1), (Get(Bash), _changes));
    }

    [Fact]
    public void Refresh_TellsWhenSomebodyElseIsInside()
    {
        FigureChip[] chips = [GetChip(DraftyDecanter), GetChip(AirCrystalAngel), GetChip(Bash)];
        Assert.All(chips, chip => Assert.NotNull(_store.Prepare(chip)));
        Assert.All(chips, chip => Assert.Null(GetContent(chip.Entry)));
        _contents.Refresh(chips);
        Assert.Equal(0, _changes);

        _store.Save<TrapFile>(DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        _store.Save<CreationCrystalFile>(AirCrystalAngel, crystal => crystal.Nickname = "Stormfeather");
        Assert.Null(GetContent(DraftyDecanter));
        _contents.Refresh(chips);
        Assert.Equal(("The Gulper", "Stormfeather", 1), (GetContent(DraftyDecanter)?.Name, GetContent(AirCrystalAngel)?.Name, _changes));

        _store.Save<TrapFile>(DraftyDecanter, trap => trap.ActiveVillain.Hat = 5);
        _contents.Refresh(chips);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task RefreshAsync_FindsWhateverHasChanged()
    {
        Assert.Null(Get(Bash));
        await _contents.RefreshAsync();
        Assert.Equal(0, _changes);

        _store.Save<SkylanderFile>(Bash, bash => (bash.Nickname, bash.Experience) = (" Bashful ", SkylanderLevels.GetExperience(4)));
        await _contents.RefreshAsync();
        Assert.Equal((new FigureProgress(Level: 4, Nickname: "Bashful"), 1), (Get(Bash), _changes));

        await _contents.RefreshAsync();
        Assert.Equal(1, _changes);

        _store.Delete(GetChip(Bash));
        await _contents.RefreshAsync();
        Assert.Equal((null, 2), (Get(Bash), _changes));
    }

    [Fact]
    public async Task RefreshAsync_WorksAgainAfterAFailure()
    {
        Assert.Null(Get(Bash));
        _store.Save<SkylanderFile>(Bash, _ => { });
        _contents.Changed += FailOnce;
        await Assert.ThrowsAsync<InvalidOperationException>(_contents.RefreshAsync);

        _store.Delete(GetChip(Bash));
        await _contents.RefreshAsync();

        Assert.Null(Get(Bash));

        void FailOnce()
        {
            _contents.Changed -= FailOnce;
            throw new InvalidOperationException("A view failed.");
        }
    }

    [Fact]
    public void AFileThatCantBeRead_ChangesNothing()
    {
        _store.Save<TrapFile>(DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        Assert.NotNull(Get(DraftyDecanter));

        _store.Broken = DraftyDecanter;
        _contents.Refresh([GetChip(DraftyDecanter)]);
        Assert.Equal(("The Gulper", 0), (GetContent(DraftyDecanter)?.Name, _changes));

        _store.Broken = AirCrystalAngel;
        Assert.Null(Get(AirCrystalAngel));
    }

    private FigureProgress? Get(SkyObjectEntry entry) => _contents.Get(GetChip(entry));

    private FigureContent? GetContent(SkyObjectEntry entry) => Get(entry)?.Content;
}
