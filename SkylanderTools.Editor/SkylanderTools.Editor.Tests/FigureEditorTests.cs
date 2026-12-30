using SkylanderTools.Common.Core.Data;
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
    [InlineData(TestFigures.Spyro, 4, 3, "Soul Gem: Spyro's Earth Pound")]
    [InlineData(TestFigures.BlastZoneTop, 3, 2, "Soul Gem: Bomb Party")]
    [InlineData(TestFigures.Chopscotch, 4, 3, "Soul Gem: Hopscotch", "Sky-Chi: Skip-a-Head")]
    public void UpgradeTree_FitsTheKindOfFigure(ushort characterId, int baseUpgrades, int pathLength, params string[] specials)
    {
        var upgrades = CreateSkylanderEditor(characterId).Upgrades;

        Assert.Equal(baseUpgrades, upgrades.Base.Slots.Count);
        Assert.Equal(pathLength, upgrades.PathA.Slots.Count);
        Assert.Equal(pathLength, upgrades.PathB.Slots.Count);
        Assert.Equal(specials, new[] { upgrades.SoulGem, upgrades.ExtraAbility }.SelectMany(group => group.Slots.Select(slot => $"{group.Title}: {slot.Name}")));
        Assert.Equal($"0 of {baseUpgrades + pathLength + specials.Length} bought", upgrades.Summary);
    }

    [Theory]
    [InlineData(TestFigures.Spyro, 0b1_111_1111)]
    [InlineData(TestFigures.BlastZoneTop, 0b1_11_111)]
    public void UpgradeTree_StoresItsUpgradesOneAfterAnother(ushort characterId, int allUpgrades)
    {
        var editor = CreateSkylanderEditor(characterId);
        var upgrades = editor.Upgrades;

        var bits = upgrades.Base.Slots.Concat(upgrades.PathA.Slots).Concat(upgrades.SoulGem.Slots).Select(slot =>
        {
            var before = editor.Figure.UpgradesPurchased;
            slot.ToggleCommand.Execute(null);
            return editor.Figure.UpgradesPurchased - before;
        }).ToList();

        Assert.Equal(Enumerable.Range(0, bits.Count).Select(bit => 1 << bit), bits);
        Assert.Equal(allUpgrades, editor.Figure.UpgradesPurchased);
        Assert.Equal($"{bits.Count} of {bits.Count} bought", upgrades.Summary);
    }

    [Fact]
    public void Path_FollowsTheUpgradesOfTheFigure()
    {
        var editor = CreateSkylanderEditor(TestFigures.Spyro);
        var (pathA, pathB) = (editor.Upgrades.PathA, editor.Upgrades.PathB);

        pathB.Slots[1].ToggleCommand.Execute(null);
        AssertPath(SkylanderSkillPath.PathB, ownedOfA: [], ownedOfB: [1]);

        pathA.Slots[0].ToggleCommand.Execute(null);
        AssertPath(SkylanderSkillPath.PathA, ownedOfA: [0, 1], ownedOfB: []);

        pathA.Slots[0].ToggleCommand.Execute(null);
        AssertPath(SkylanderSkillPath.PathA, ownedOfA: [1], ownedOfB: []);

        pathA.Slots[1].ToggleCommand.Execute(null);
        AssertPath(SkylanderSkillPath.None, ownedOfA: [], ownedOfB: []);

        void AssertPath(SkylanderSkillPath path, int[] ownedOfA, int[] ownedOfB)
        {
            Assert.Equal(path, editor.Figure.SkillPath);
            Assert.Equal((path is SkylanderSkillPath.PathA, path is SkylanderSkillPath.PathB), (pathA.IsActive, pathB.IsActive));
            Assert.Equal(ownedOfA, GetOwned(pathA));
            Assert.Equal(ownedOfB, GetOwned(pathB));
            Assert.Equal($"{ownedOfA.Length + ownedOfB.Length} of 8 bought", editor.Upgrades.Summary);
        }

        static int[] GetOwned(UpgradeGroupViewModel path) => [.. Enumerable.Range(0, path.Slots.Count).Where(index => path.Slots[index].IsUnlocked)];
    }

    [Fact]
    public void Quests_AreOfferedForEveryGameTheFigureWorksIn()
    {
        Assert.Equal(["Giants", "SWAP Force"], CreateSkylanderEditor(TestFigures.Spyro).Quests.Groups.Select(group => group.Title));
        Assert.Equal(["SWAP Force"], CreateSkylanderEditor(TestFigures.BlastZoneTop).Quests.Groups.Select(group => group.Title));
        Assert.False(CreateSkylanderEditor(TestFigures.Chopscotch).Quests.HasQuests);
    }

    [Fact]
    public void Quest_CountsInTheUnitOfItsGoal()
    {
        var editor = CreateSkylanderEditor(TestFigures.HotHead);
        var quest = editor.Quests.Groups[1].Quests[^1];

        editor.Figure.SwapForceOwnQuestProgress = 30000;
        Assert.Equal(("Buggy Breakthrough", "2,500 / 5,000", false), (quest.Label, quest.Status, quest.IsComplete));

        quest.Value = 5000;
        Assert.Equal(60000, editor.Figure.SwapForceOwnQuestProgress);
        Assert.True(quest.IsComplete);
    }

    [Fact]
    public void Quest_FollowsTheSameValueInTheStats()
    {
        var editor = CreateSkylanderEditor(TestFigures.Spyro);
        var quest = editor.Quests.Groups[0].Quests[0];
        var changes = new List<string?>();
        quest.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        editor.Figure.MonsterMasherProgress = 1000;

        Assert.Equal("1,000 / 1,000", quest.Status);
        Assert.Equal("1,000", editor.History.DefeatedEnemies?.ValueText);
        Assert.Contains(nameof(QuestViewModel.Value), changes);
        Assert.Contains(nameof(QuestViewModel.ValueText), changes);
        Assert.Contains(nameof(QuestViewModel.Status), changes);
    }

    [Fact]
    public void Quests_CountWhatIsCompleted()
    {
        var quests = CreateSkylanderEditor(TestFigures.Spyro).Quests;
        Assert.Equal("0 of 18 completed", quests.Summary);

        quests.Groups[0].Quests.Single(quest => quest.Label == "Chow Hound").Value = 50;
        quests.Groups[1].Quests.Single(quest => quest.Label == "Totally Maxed Out").IsComplete = true;

        Assert.Equal("2 of 18 completed", quests.Summary);
        Assert.Equal(2 / 18.0, quests.CompletedShare, precision: 6);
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
        var editor = CreateSkylanderEditor(TestFigures.Chopscotch);
        editor.Figure.Experience = 1600;

        Assert.Equal(new LevelProgress(2, 0.5, "600 more to level 3"), editor.Level);

        editor.Figure.Experience = (uint)editor.LevelStarts[^1];
        Assert.Equal(new LevelProgress(20, 1, "Highest level"), editor.Level);
    }

    [Theory]
    [InlineData(TestFigures.Spyro, 10, 33000u, "Spyro’s Adventure")]
    [InlineData(TestFigures.HotHead, 15, 98535u, "Giants")]
    public void Level_EndsWithTheGameOfTheFigureUnlessAdvancedModeIsOn(ushort characterId, int maxLevel, uint maxExperience, string game)
    {
        const uint overallMaxExperience = 199535;
        var advancedMode = new AdvancedModeViewModel();
        var editor = CreateSkylanderEditor(characterId, advancedMode);
        AssertMarks(maxLevel, maxExperience);

        editor.Figure.Experience = maxExperience;
        Assert.Equal(new LevelProgress(maxLevel, 1, $"Highest level in {game}"), editor.Level);

        advancedMode.IsOn = true;
        AssertMarks(20, overallMaxExperience);
        Assert.EndsWith($" more to level {maxLevel + 1}", editor.Level.NextLevelText, StringComparison.Ordinal);

        editor.Figure.Experience = overallMaxExperience;
        Assert.Equal(new LevelProgress(20, 1, "Highest level"), editor.Level);

        advancedMode.IsOn = false;
        AssertMarks(maxLevel, maxExperience);
        Assert.Equal(new LevelProgress(20, 1, $"Above level {maxLevel}, the highest in {game}"), editor.Level);
        Assert.Equal(overallMaxExperience, editor.Figure.Experience);

        void AssertMarks(int count, uint last) => Assert.Equal((count, last), (editor.ExperienceMarks.Count, editor.ExperienceMarks[^1]));
    }

    [Fact]
    public void Ring_FillsWithEveryPointAndStartsAgainWithEveryLevel()
    {
        var skylander = CreateSkylanderEditor(TestFigures.Spyro);
        AssertRing(skylander, skylander.LevelStarts, 10, experience => skylander.Figure.Experience = experience);

        var sensei = CreateSkylanderEditor(TestFigures.Chopscotch);
        AssertRing(sensei, sensei.LevelStarts, 20, experience => sensei.Figure.Experience = experience);

        var vehicle = new VehicleEditorViewModel(TestFigures.Create<VehicleFile>(TestFigures.JetStream), TestFigures.Catalog, new AdvancedModeViewModel());
        AssertRing(vehicle, vehicle.LevelStarts, 20, experience => vehicle.Figure.Experience = experience);

        var crystal = CreateCrystalEditor(TestFigures.MagicCrystal);
        AssertRing(crystal, crystal.LevelStarts, 80, experience => crystal.Figure.Experience = experience);
    }

    [Fact]
    public void Appearance_OffersEveryValueThatTheClassDoesNotDecideOnce()
    {
        var figure = new CyosAppearance { BattleClass = 3 };
        var items = new AppearanceViewModel(figure, SkylanderElement.Fire, TestFigures.Catalog).Groups.SelectMany(group => group.Items).ToList();
        var selectors = items.OfType<AppearancePartViewModel>().SelectMany(part => part.Colors.Select(color => color.Selector).Prepend(part.Selector));

        var changedFields = selectors.Select(selector => FindChange(() => selector.Selected = selector.Options.First(option => option != selector.Selected)))
            .Concat(items.OfType<AppearanceSizeViewModel>().Select(size => FindChange(() => size.Value = size.Maximum)));

        Assert.Equal(CyosAppearance.Fields.Except([CyosField.BattleClass, CyosField.SecondaryWeapon]), changedFields.Order());

        CyosField FindChange(Action change)
        {
            var before = figure.Clone();
            change();
            return CyosAppearance.Fields.Single(field => figure[field] != before[field]);
        }
    }

    [Fact]
    public void Appearance_KeepsValuesThatHaveNoName()
    {
        var figure = new CyosAppearance { BattleClass = 1, [CyosField.Head] = 156, [CyosField.Headgear] = 1023 };
        var body = new AppearanceViewModel(figure, SkylanderElement.Fire, TestFigures.Catalog).Groups[0];
        var gear = new AppearanceViewModel(figure, SkylanderElement.Fire, TestFigures.Catalog).Groups[1];

        Assert.Equal("Unknown (#156)", body.Items.OfType<AppearancePartViewModel>().Single(part => part.Name == "Head").Choice);
        Assert.Equal("Not set", body.Items.OfType<AppearancePartViewModel>().Single(part => part.Name == "Chest").Choice);
        Assert.Equal("Not set", gear.Items.OfType<AppearancePartViewModel>().Single(part => part.Name == "Headgear").Choice);
    }

    [Fact]
    public void BattleClass_ChangesTheWeaponAndPowersOnOffer()
    {
        var crystal = CreateCrystalEditor(TestFigures.MagicCrystal);

        crystal.BattleClass.Selected = crystal.BattleClass.Options.Single(option => option.Name == "Quickshot");
        var powers = crystal.Appearance.Groups.Single(group => group.Name == "Powers");
        Assert.Equal("Quad Cannons", crystal.Appearance.Groups.Single(group => group.Name == "Gear").Summary);
        Assert.Equal("Marksman, Not set, Death Blossom", powers.Summary);
        Assert.Equal([2, 9, 4], powers.Items.OfType<AppearancePartViewModel>().Select(part => part.Selector.Options.Count));

        crystal.BattleClass.Selected = crystal.BattleClass.Options.Single(option => option.Name == "Knight");
        Assert.Equal("Trusty Sword", crystal.Appearance.Groups.Single(group => group.Name == "Gear").Summary);
        Assert.Equal("Duelist, Not set, Upper-Cutting Sword", powers.Summary);
    }

    [Fact]
    public void ElementOfAPrintedImaginator_ChangesItsElementalPower()
    {
        var printed = CreateCrystalEditor(TestFigures.PrintedImaginator);
        printed.Element.Selected = printed.Element.Options.Single(option => option.Name == "Earth");
        Assert.Equal(100, printed.Figure.Appearance[CyosField.ElementalPower]);

        printed.Element.Selected = printed.Element.Options.Single(option => option.Name == "Dark");
        Assert.Equal(450, printed.Figure.Appearance[CyosField.ElementalPower]);

        var crystal = CreateCrystalEditor(TestFigures.MagicCrystal);
        crystal.Element.Selected = crystal.Element.Options.Single(option => option.Name == "Earth");
        Assert.Equal(0, crystal.Figure.Appearance[CyosField.ElementalPower]);
    }

    [Fact]
    public void EveryEdit_IsReported()
    {
        var editor = new FigureEditorFactory(TestFigures.Catalog, new AdvancedModeViewModel()).Create(TestFigures.Create<CreationCrystalFile>(TestFigures.MagicCrystal));
        var crystal = Assert.IsType<CreationCrystalEditorViewModel>(editor);
        var changes = 0;
        crystal.Changed += () => changes++;

        var head = crystal.Appearance.Groups[0].Items.OfType<AppearancePartViewModel>().First().Selector;
        head.Selected = head.Options[5];
        crystal.BattleClass.Selected = crystal.BattleClass.Options[^1];
        crystal.Figure.Nickname = "CY";

        Assert.Equal(3, changes);
    }

    private static CreationCrystalEditorViewModel CreateCrystalEditor(ushort characterId)
        => new(TestFigures.Create<CreationCrystalFile>(characterId), TestFigures.Catalog, new AdvancedModeViewModel());

    private static SkylanderEditorViewModel CreateSkylanderEditor(ushort characterId, AdvancedModeViewModel? advancedMode = null)
        => new(TestFigures.Create<SkylanderFile>(characterId), TestFigures.Catalog, advancedMode ?? new AdvancedModeViewModel());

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
