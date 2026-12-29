using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The editor of a Skylander: hats, progress, upgrades, Heroic Challenges, quests and play history.</summary>
public sealed class SkylanderEditorViewModel : SkyFileEditorViewModel
{
    private readonly IFigureCatalogService _catalog;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    /// <param name="advancedMode">Whether the values the game counts by itself can be edited.</param>
    public SkylanderEditorViewModel(SkylanderFile figure, IFigureCatalogService catalog, AdvancedModeViewModel advancedMode) : base(figure, advancedMode)
    {
        _catalog = catalog;
        Figure = figure;
        LevelStarts = LevelProgress.GetLevelStarts(SkylanderLevels.MaxLevel, level => SkylanderLevels.GetExperience(level, figure.GiantsExperienceCap));
        var hats = catalog.GetHats();
        Hat = new(hats, () => figure.HatEquipId, id => figure.HatEquipId = (ushort)id);
        Hats = new(hats, Hat, catalog);
        Upgrades = new(figure, catalog);
        Challenges = new(figure, catalog.GetHeroicChallenges(), advancedMode);
        Quests = new(figure, catalog, advancedMode);
        History = new(
            new("First played", () => figure.FirstPlayed, value => figure.FirstPlayed = value),
            new("Last played", () => figure.LastPlayed, value => figure.LastPlayed = value),
            () => figure.TimeOnPortalSeconds,
            value => figure.TimeOnPortalSeconds = value,
            advancedMode,
            figure.Entry is SkylanderEntry { Half: SwapForceHalf.Bottom } ? null : QuestGroupViewModel.CreateEnemyCounter(figure, "Enemies defeated"));
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The figure under edit.</summary>
    public SkylanderFile Figure { get; }

    public OptionSelectorViewModel Hat { get; }

    public HatsViewModel Hats { get; }

    public UpgradeTreeViewModel Upgrades { get; }

    public HeroicChallengesViewModel Challenges { get; }

    public QuestsViewModel Quests { get; }

    public PlayHistoryViewModel History { get; }

    /// <summary>The experience at which every level starts.</summary>
    public IReadOnlyList<double> LevelStarts { get; }

    /// <inheritdoc/>
    public override LevelProgress Level => LevelProgress.Create(Figure.Level, Figure.Experience, LevelStarts);

    /// <inheritdoc/>
    public override ObservableObject? GetPage(EditorPage page) => page switch
    {
        EditorPage.Hats => Hats,
        EditorPage.Challenges => Challenges,
        EditorPage.Quests when Quests.HasQuests => Quests,
        _ => base.GetPage(page),
    };

    /// <inheritdoc/>
    public override void RefreshPictures()
    {
        var hats = _catalog.GetHats();
        Hat.Replace(hats);
        Hats.Replace(hats);
    }

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SkylanderFile.Experience))
            OnPropertyChanged(nameof(Level));
    }
}
