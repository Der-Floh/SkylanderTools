using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The editor of a Skylander: hat, progress, upgrades, Heroic Challenges, quests and play history.</summary>
public sealed class SkylanderEditorViewModel : FigureEditorViewModel
{
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    /// <param name="advancedMode">Whether the values the game counts by itself can be edited.</param>
    public SkylanderEditorViewModel(SkylanderFile figure, IFigureCatalogService catalog, AdvancedModeViewModel advancedMode) : base(figure, advancedMode)
    {
        Figure = figure;
        LevelStarts = LevelProgress.GetLevelStarts(SkylanderLevels.MaxLevel, figure.GiantsExperienceCap);
        Hat = new(catalog.GetHats(), () => figure.HatEquipId, id => figure.HatEquipId = (ushort)id);
        Upgrades = new(figure, catalog.GetUpgradeTreeShape(figure.Entry));
        Challenges = new(figure, catalog.GetHeroicChallenges(), advancedMode);
        Quests = new(figure, advancedMode);
        History = new(
            new("First played", () => figure.FirstPlayed, value => figure.FirstPlayed = value),
            new("Last played", () => figure.LastPlayed, value => figure.LastPlayed = value),
            () => figure.TimeOnPortalSeconds,
            value => figure.TimeOnPortalSeconds = value,
            advancedMode,
            QuestGroupViewModel.CreateEnemyCounter(figure, "Enemies defeated"));
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The figure under edit.</summary>
    public SkylanderFile Figure { get; }

    public OptionSelectorViewModel Hat { get; }

    public UpgradeTreeViewModel Upgrades { get; }

    public HeroicChallengesViewModel Challenges { get; }

    public QuestsViewModel Quests { get; }

    public PlayHistoryViewModel History { get; }

    /// <summary>The experience at which every level starts.</summary>
    public IReadOnlyList<double> LevelStarts { get; }

    /// <inheritdoc/>
    public override LevelProgress Level
        => LevelProgress.Create(Figure.Level, SkylanderLevels.MaxLevel, Figure.Experience, Figure.GiantsExperienceCap);

    /// <inheritdoc/>
    public override ObservableObject? GetPage(EditorPage page) => page switch
    {
        EditorPage.Challenges => Challenges,
        EditorPage.Quests when Quests.HasQuests => Quests,
        _ => base.GetPage(page),
    };

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SkylanderFile.Experience))
            OnPropertyChanged(nameof(Level));
    }
}
