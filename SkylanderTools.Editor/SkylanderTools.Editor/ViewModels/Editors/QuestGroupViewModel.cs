using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The quests a figure can complete in one game.</summary>
/// <param name="Title">The title of the group.</param>
/// <param name="Quests">The quests of the game.</param>
public sealed record QuestGroupViewModel(string Title, IReadOnlyList<QuestViewModel> Quests)
{
    private const int EnemyGoal = 1000;

    /// <summary>Creates the groups of a figure, one for each game that has quests for it.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the quests.</param>
    public static IReadOnlyList<QuestGroupViewModel> CreateFor(SkylanderFile figure, IFigureCatalogService catalog)
    {
        return [.. new QuestGroupViewModel[]
        {
            new("Giants", CreateQuests(SkylanderGame.Giants, CreateGiantsCounters(figure))),
            new("SWAP Force", CreateQuests(SkylanderGame.SwapForce, CreateSwapForceCounters(figure))),
        }.Where(group => group.Quests.Count > 0)];

        IReadOnlyList<QuestViewModel> CreateQuests(SkylanderGame game, IReadOnlyList<QuestCounter> counters)
            => [.. catalog.GetQuests(game, figure.Entry).Zip(counters, (quest, counter) => new QuestViewModel(figure, quest, counter))];
    }

    /// <summary>Creates the counter of defeated enemies, which the first quest of Giants is based on.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="label">The name to show.</param>
    public static QuestViewModel CreateEnemyCounter(SkylanderFile figure, string label)
        => new(figure, new QuestEntry { DisplayName = label, Goal = EnemyGoal }, CreateGiantsCounters(figure)[0]);

    // Both lists are in the order of the catalog: the shared quests, those of the element and the Skylander's own one.
    private static IReadOnlyList<QuestCounter> CreateGiantsCounters(SkylanderFile figure) =>
    [
        new(nameof(figure.MonsterMasherProgress), () => figure.MonsterMasherProgress, value => figure.MonsterMasherProgress = (ushort)value),
        new(nameof(figure.ChowHoundProgress), () => figure.ChowHoundProgress, value => figure.ChowHoundProgress = (byte)value),
        new(nameof(figure.ArenaArtistComplete), () => ToInt(figure.ArenaArtistComplete), value => figure.ArenaArtistComplete = value != 0),
        new(nameof(figure.BattleChampProgress), () => figure.BattleChampProgress, value => figure.BattleChampProgress = (byte)value),
        new(nameof(figure.HeroicChallengerComplete), () => ToInt(figure.HeroicChallengerComplete), value => figure.HeroicChallengerComplete = value != 0),
        new(nameof(figure.ElementalistProgress), () => figure.ElementalistProgress, value => figure.ElementalistProgress = (ushort)value),
        new(nameof(figure.GiantsElementalQuest1Progress), () => figure.GiantsElementalQuest1Progress, value => figure.GiantsElementalQuest1Progress = (ushort)value),
        new(nameof(figure.GiantsElementalQuest2Progress), () => figure.GiantsElementalQuest2Progress, value => figure.GiantsElementalQuest2Progress = (ushort)value),
        new(nameof(figure.GiantsOwnQuestProgress), () => figure.GiantsOwnQuestProgress, value => figure.GiantsOwnQuestProgress = (ushort)value),
    ];

    private static IReadOnlyList<QuestCounter> CreateSwapForceCounters(SkylanderFile figure) =>
    [
        new(nameof(figure.BadguyBasherProgress), () => figure.BadguyBasherProgress, value => figure.BadguyBasherProgress = (ushort)value),
        new(nameof(figure.FruitFrontiersmanProgress), () => figure.FruitFrontiersmanProgress, value => figure.FruitFrontiersmanProgress = (byte)value),
        new(nameof(figure.FlawlessChallengerComplete), () => ToInt(figure.FlawlessChallengerComplete), value => figure.FlawlessChallengerComplete = value != 0),
        new(nameof(figure.TrueGladiatorProgress), () => figure.TrueGladiatorProgress, value => figure.TrueGladiatorProgress = (byte)value),
        new(nameof(figure.TotallyMaxedOutComplete), () => ToInt(figure.TotallyMaxedOutComplete), value => figure.TotallyMaxedOutComplete = value != 0),
        new(nameof(figure.SwapForceElementalistProgress), () => figure.SwapForceElementalistProgress, value => figure.SwapForceElementalistProgress = (ushort)value),
        new(nameof(figure.SwapForceElementalQuest1Progress), () => figure.SwapForceElementalQuest1Progress, value => figure.SwapForceElementalQuest1Progress = (ushort)value),
        new(nameof(figure.SwapForceElementalQuest2Progress), () => figure.SwapForceElementalQuest2Progress, value => figure.SwapForceElementalQuest2Progress = (ushort)value),
        new(nameof(figure.SwapForceOwnQuestProgress), () => figure.SwapForceOwnQuestProgress, value => figure.SwapForceOwnQuestProgress = (ushort)value),
    ];

    private static int ToInt(bool value) => value ? 1 : 0;
}
