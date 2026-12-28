using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.ViewModels.Editors;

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
        var timestamp = new TimestampViewModel("Last played", () => value, newValue => value = newValue);
        Assert.Equal("Never", timestamp.Display);

        timestamp.Date = new DateTime(2016, 2, 29);
        timestamp.Time = new TimeSpan(23, 5, 0);

        Assert.Equal(new DateTime(2016, 2, 29, 23, 5, 0), value);
        Assert.Equal("Feb 29, 2016, 23:05", timestamp.Display);

        timestamp.Date = null;
        Assert.Null(value);
    }

    [Fact]
    public void Timestamp_WithOnlyATime_BelongsToToday()
    {
        DateTime? value = null;
        var timestamp = new TimestampViewModel("Last played", () => value, newValue => value = newValue) { Time = new TimeSpan(8, 30, 0) };

        Assert.Equal(DateTime.Today, timestamp.Date);
        Assert.Equal(DateTime.Today.AddHours(8.5), value);
    }

    [Theory]
    [InlineData(TestFigures.Spyro, 3, "Soul Gem")]
    [InlineData(TestFigures.BlastZoneTop, 2, "Soul Gem")]
    [InlineData(TestFigures.Chopscotch, 3, "Soul Gem", "Sky-Chi")]
    public void UpgradeTree_FitsTheKindOfFigure(ushort characterId, int pathLength, params string[] finalUpgrades)
    {
        var upgrades = CreateSkylanderEditor(characterId).Upgrades;

        Assert.Equal(4, upgrades.BaseUpgrades.Count);
        Assert.Equal(pathLength, upgrades.PathAUpgrades.Count);
        Assert.Equal(pathLength, upgrades.PathBUpgrades.Count);
        Assert.Equal(finalUpgrades, upgrades.FinalUpgrades.Select(slot => slot.Label));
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
        Assert.Equal("1 of 8 bought", editor.Upgrades.Summary);
    }

    [Fact]
    public void Quests_AreOfferedForEveryGameTheFigureWorksIn()
    {
        Assert.Equal(["Giants", "SWAP Force"], CreateSkylanderEditor(TestFigures.Spyro).Quests.Groups.Select(group => group.Title));
        Assert.Equal(["SWAP Force"], CreateSkylanderEditor(TestFigures.BlastZoneTop).Quests.Groups.Select(group => group.Title));
        Assert.False(CreateSkylanderEditor(TestFigures.Chopscotch).Quests.HasQuests);
    }

    [Fact]
    public void Quest_FollowsTheSameValueInTheStats()
    {
        var editor = CreateSkylanderEditor(TestFigures.Spyro);
        var quest = editor.Quests.Groups[0].Quests[0];
        var changes = new List<string?>();
        quest.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        editor.Figure.MonsterMasherProgress = 250;

        Assert.Equal("250 / 1,000", quest.Status);
        Assert.Equal(250, editor.History.DefeatedEnemies?.Value);
        Assert.Contains(nameof(QuestViewModel.Value), changes);
        Assert.Contains(nameof(QuestViewModel.Status), changes);
    }

    [Fact]
    public void Quests_CountWhatIsCompleted()
    {
        var quests = CreateSkylanderEditor(TestFigures.Spyro).Quests;
        Assert.Equal("0 of 12 completed", quests.Summary);

        quests.Groups[0].Quests.Single(quest => quest.Label == "Chow Hound").Value = 50;
        quests.Groups[1].Quests.Single(quest => quest.Label == "Totally Maxed Out").IsComplete = true;

        Assert.Equal("2 of 12 completed", quests.Summary);
        Assert.Equal(2 / 12.0, quests.CompletedShare, precision: 6);
    }

    [Fact]
    public void HeroicChallenges_CountWhatIsCompleted()
    {
        var editor = CreateSkylanderEditor(TestFigures.Spyro);
        editor.Challenges.Challenges[3].IsComplete = true;

        Assert.NotEqual(0UL, editor.Figure.HeroicChallenges);
        Assert.Equal($"1 of {editor.Challenges.Challenges.Count} completed", editor.Challenges.Summary);

        editor.Challenges.Challenges[3].IsComplete = false;
        Assert.Equal(0UL, editor.Figure.HeroicChallenges);
    }

    [Fact]
    public void Level_ShowsTheWayToTheNextOne()
    {
        var editor = CreateSkylanderEditor(TestFigures.Spyro);
        editor.Figure.Experience = 1600;

        Assert.Equal(new LevelProgress(2, 0.5, "600 more to level 3"), editor.Level);

        editor.Figure.Experience = (uint)editor.LevelStarts[^1];
        Assert.Equal(new LevelProgress(20, 1, "Highest level"), editor.Level);
    }

    [Fact]
    public void Ring_FillsWithEveryPointAndStartsAgainWithEveryLevel()
    {
        var skylander = CreateSkylanderEditor(TestFigures.Spyro);
        AssertRing(skylander, skylander.LevelStarts, 20, experience => skylander.Figure.Experience = experience);

        var vehicle = new VehicleEditorViewModel(TestFigures.Create<VehicleFile>(TestFigures.JetStream), TestFigures.Catalog, new AdvancedModeViewModel());
        AssertRing(vehicle, vehicle.LevelStarts, 20, experience => vehicle.Figure.Experience = experience);

        var crystal = new CreationCrystalEditorViewModel(TestFigures.Create<CreationCrystalFile>(TestFigures.MagicCrystal), TestFigures.Catalog, new AdvancedModeViewModel());
        AssertRing(crystal, crystal.LevelStarts, 80, experience => crystal.Figure.Experience = experience);
    }

    [Fact]
    public void Appearance_ShowsEveryValueOfTheFigureOnce()
    {
        var appearance = new AppearanceViewModel(new CyosAppearance());

        var shown = appearance.Groups.SelectMany(group => group.Values).Select(value => value.Name).Append(CyosAppearance.BattleClassField);
        Assert.Equal(CyosAppearance.Schema.Select(field => field.Name).Order(), shown.Order());
        Assert.All(appearance.Groups, group => Assert.NotEmpty(group.Values));
    }

    [Fact]
    public void EveryEdit_IsReported()
    {
        var editor = new FigureEditorFactory(TestFigures.Catalog, new AdvancedModeViewModel()).Create(TestFigures.Create<CreationCrystalFile>(TestFigures.MagicCrystal));
        var crystal = Assert.IsType<CreationCrystalEditorViewModel>(editor);
        var changes = 0;
        crystal.Changed += () => changes++;

        crystal.Appearance.Groups[0].Values[0].Value = 5;
        crystal.BattleClass.Selected = crystal.BattleClass.Options[^1];
        crystal.Figure.Nickname = "CY";

        Assert.Equal(3, changes);
    }

    private static SkylanderEditorViewModel CreateSkylanderEditor(ushort characterId)
        => new(TestFigures.Create<SkylanderFile>(characterId), TestFigures.Catalog, new AdvancedModeViewModel());

    private static void AssertRing(FigureEditorViewModel editor, IReadOnlyList<double> levelStarts, int maxLevel, Action<uint> setExperience)
    {
        Assert.Equal(maxLevel, levelStarts.Count);
        for (var level = 1; level < maxLevel; level++)
        {
            var (start, nextStart) = ((uint)levelStarts[level - 1], (uint)levelStarts[level]);
            Assert.Equal(0, GetRingAngle(start, level));
            Assert.InRange(GetRingAngle(start + 1, level), double.Epsilon, 1);
            Assert.InRange(GetRingAngle(nextStart - 1, level), GetRingAngle(nextStart - 2, level) + double.Epsilon, 348);
        }

        Assert.Equal(360, GetRingAngle((uint)levelStarts[^1], maxLevel));

        double GetRingAngle(uint experience, int expectedLevel)
        {
            setExperience(experience);
            Assert.Equal(expectedLevel, editor.Level?.Level);
            return editor.Level!.RingAngle;
        }
    }
}
