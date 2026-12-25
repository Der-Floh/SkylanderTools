using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;
using SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public class FigureEditorTests
{
    private static readonly IReadOnlyList<FigureOption> Options = [new(0, "None", null), new(7, "Seven", null)];

    [Fact]
    public void OptionSelector_KeepsAnUnknownValue()
    {
        var id = 495;
        var selector = new OptionSelectorViewModel(Options, () => id, value => id = value);

        Assert.Equal("Unknown (#495)", selector.Selected?.Name);
        selector.Selected = null;
        Assert.Equal(495, id);

        selector.Selected = Options[1];
        Assert.Equal(7, id);
    }

    [Fact]
    public void Timestamp_CombinesDateAndTime()
    {
        DateTime? value = null;
        var timestamp = new TimestampViewModel(() => value, newValue => value = newValue);
        Assert.Equal("No Data", timestamp.Display);

        timestamp.Date = new DateTimeOffset(2016, 2, 29, 0, 0, 0, TimeSpan.FromHours(5));
        timestamp.Time = new TimeSpan(23, 5, 0);

        Assert.Equal(new DateTime(2016, 2, 29, 23, 5, 0), value);
        Assert.Equal("February 29, 2016, 11:05 PM", timestamp.Display);

        timestamp.Date = null;
        Assert.Null(value);
    }

    [Fact]
    public void Timestamp_WithOnlyATime_BelongsToToday()
    {
        DateTime? value = null;
        var timestamp = new TimestampViewModel(() => value, newValue => value = newValue) { Time = new TimeSpan(8, 30, 0) };

        Assert.Equal(DateTime.Today, timestamp.Date?.DateTime);
        Assert.Equal(DateTime.Today.AddHours(8.5), value);
    }

    [Theory]
    [InlineData(TestFigures.Spyro, 3, null)]
    [InlineData(TestFigures.BlastZoneTop, 2, null)]
    [InlineData(TestFigures.Chopscotch, 3, "SC")]
    public void UpgradeTree_FitsTheKindOfFigure(ushort characterId, int pathLength, string? extraAbility)
    {
        var upgrades = CreateSkylanderEditor(characterId).Upgrades;

        Assert.Equal(4, upgrades.BaseUpgrades.Count);
        Assert.Equal(pathLength, upgrades.PathAUpgrades.Count);
        Assert.Equal(pathLength, upgrades.PathBUpgrades.Count);
        Assert.Equal(extraAbility, upgrades.ExtraAbility?.Label);
    }

    [Fact]
    public void PathUpgrade_ChoosesThePathFirst()
    {
        var editor = CreateSkylanderEditor(TestFigures.Spyro);
        var slot = editor.Upgrades.PathBUpgrades[0];

        slot.ClickCommand.Execute(null);
        Assert.Equal(SkylanderSkillPath.PathB, editor.Figure.SkillPath);
        Assert.False(slot.IsUnlocked);

        slot.ClickCommand.Execute(null);
        Assert.True(slot.IsUnlocked);
        Assert.False(editor.Upgrades.PathAUpgrades[0].IsUnlocked);
        Assert.Equal("1 / 8 upgrades purchased", editor.Upgrades.Summary);
    }

    [Fact]
    public void Quests_AreOfferedForEveryGameTheFigureWorksIn()
    {
        Assert.Equal(["Giants", "SWAP Force"], CreateSkylanderEditor(TestFigures.Spyro).QuestGroups.Select(group => group.Title));
        Assert.Equal(["SWAP Force"], CreateSkylanderEditor(TestFigures.BlastZoneTop).QuestGroups.Select(group => group.Title));
        Assert.False(CreateSkylanderEditor(TestFigures.Chopscotch).HasQuests);
    }

    [Fact]
    public void Quest_FollowsTheSameValueInTheStats()
    {
        var editor = CreateSkylanderEditor(TestFigures.Spyro);
        var quest = editor.QuestGroups[0].Quests[0];
        var changes = new List<string?>();
        quest.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        editor.Figure.MonsterMasherProgress = 250;

        Assert.Equal("250 / 1000", quest.Status);
        Assert.Contains(nameof(QuestViewModel.Value), changes);
        Assert.Contains(nameof(QuestViewModel.Status), changes);
    }

    [Fact]
    public void EveryEdit_IsReported()
    {
        var editor = new FigureEditorFactory(TestFigures.Catalog).Create(TestFigures.Create<CreationCrystalFile>(TestFigures.MagicCrystal));
        var crystal = Assert.IsType<CreationCrystalEditorViewModel>(editor);
        var changes = 0;
        crystal.Changed += () => changes++;

        crystal.AppearanceRows[0].Value = 5;
        crystal.BattleClass.Selected = crystal.BattleClass.Options[^1];
        crystal.Figure.Nickname = "CY";

        Assert.Equal(3, changes);
    }

    private static SkylanderEditorViewModel CreateSkylanderEditor(ushort characterId)
        => new(TestFigures.Create<SkylanderFile>(characterId), TestFigures.Catalog);
}
