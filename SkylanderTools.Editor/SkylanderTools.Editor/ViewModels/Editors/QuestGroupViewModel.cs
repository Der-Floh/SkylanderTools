using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The quests a figure can complete in one game.</summary>
/// <param name="Title">The title of the group.</param>
/// <param name="Quests">The quests of the game.</param>
public sealed record QuestGroupViewModel(string Title, IReadOnlyList<QuestViewModel> Quests)
{
    private const string DefeatIcon = "EnemyIcon";
    private const string FoodIcon = "FoodIcon";
    private const string ArenaIcon = "ArenaIcon";
    private const string BattleIcon = "BattleIcon";
    private const string ChallengeIcon = "MedalIcon";
    private const string ElementIcon = "ElementIcon";

    /// <summary>Creates the groups of a figure. Giants and SWAP Force have quests for every Skylander that
    /// can be used in them, which includes those of older games.</summary>
    /// <param name="figure">The figure under edit.</param>
    public static IReadOnlyList<QuestGroupViewModel> CreateFor(SkylanderFile figure)
    {
        var groups = new List<QuestGroupViewModel>();
        if (figure.Entry?.Game <= SkylanderGame.Giants)
            groups.Add(new("Giants", CreateGiantsQuests(figure)));
        if (figure.Entry?.Game <= SkylanderGame.SwapForce)
            groups.Add(new("SWAP Force", CreateSwapForceQuests(figure)));
        return groups;
    }

    /// <summary>Creates the counter of defeated enemies, which the first quest of Giants is based on.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="label">The name to show.</param>
    public static QuestViewModel CreateEnemyCounter(SkylanderFile figure, string label)
        => new(figure, nameof(figure.MonsterMasherProgress), DefeatIcon, label, 1000, () => figure.MonsterMasherProgress, value => figure.MonsterMasherProgress = (ushort)value);

    private static IReadOnlyList<QuestViewModel> CreateGiantsQuests(SkylanderFile figure) =>
    [
        CreateEnemyCounter(figure, "Monster Masher"),
        new(figure, nameof(figure.ChowHoundProgress), FoodIcon, "Chow Hound", 50, () => figure.ChowHoundProgress, value => figure.ChowHoundProgress = (byte)value),
        new(figure, nameof(figure.ArenaArtistComplete), ArenaIcon, "Arena Artist", null, () => ToInt(figure.ArenaArtistComplete), value => figure.ArenaArtistComplete = value != 0),
        new(figure, nameof(figure.BattleChampProgress), BattleIcon, "Battle Champ", 10, () => figure.BattleChampProgress, value => figure.BattleChampProgress = (byte)value),
        new(figure, nameof(figure.HeroicChallengerComplete), ChallengeIcon, "Heroic Challenger", null, () => ToInt(figure.HeroicChallengerComplete), value => figure.HeroicChallengerComplete = value != 0),
        new(figure, nameof(figure.ElementalistProgress), ElementIcon, "Elementalist", 7500, () => figure.ElementalistProgress, value => figure.ElementalistProgress = (ushort)value),
    ];

    private static IReadOnlyList<QuestViewModel> CreateSwapForceQuests(SkylanderFile figure) =>
    [
        new(figure, nameof(figure.BadguyBasherProgress), DefeatIcon, "Bad Guy Basher", 1000, () => figure.BadguyBasherProgress, value => figure.BadguyBasherProgress = (ushort)value),
        new(figure, nameof(figure.FruitFrontiersmanProgress), FoodIcon, "Fruit Frontiersman", 15, () => figure.FruitFrontiersmanProgress, value => figure.FruitFrontiersmanProgress = (byte)value),
        new(figure, nameof(figure.FlawlessChallengerComplete), ArenaIcon, "Flawless Challenger", null, () => ToInt(figure.FlawlessChallengerComplete), value => figure.FlawlessChallengerComplete = value != 0),
        new(figure, nameof(figure.TrueGladiatorProgress), BattleIcon, "True Gladiator", 10, () => figure.TrueGladiatorProgress, value => figure.TrueGladiatorProgress = (byte)value),
        new(figure, nameof(figure.TotallyMaxedOutComplete), ChallengeIcon, "Totally Maxed Out", null, () => ToInt(figure.TotallyMaxedOutComplete), value => figure.TotallyMaxedOutComplete = value != 0),
        new(figure, nameof(figure.SwapForceElementalistProgress), ElementIcon, "Elementalist", 7500, () => figure.SwapForceElementalistProgress, value => figure.SwapForceElementalistProgress = (ushort)value),
    ];

    private static int ToInt(bool value) => value ? 1 : 0;
}
