using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The editor of a Skylander: hats, progress, upgrades, Heroic Challenges, quests and play history. The highest level and the hats
/// are those of the game that the figure came out with, unless Advanced mode is on.</summary>
public sealed partial class SkylanderEditorViewModel : SkyFileEditorViewModel, IDisposable
{
    private const SkylanderGame NewestGame = SkylanderGame.Imaginators;

    private readonly IFigureCatalogService _catalog;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    /// <param name="advancedMode">Whether everything can be edited, without the limits of the figure's game.</param>
    public SkylanderEditorViewModel(SkylanderFile figure, IFigureCatalogService catalog, AdvancedModeViewModel advancedMode) : base(figure, advancedMode)
    {
        _catalog = catalog;
        Figure = figure;
        Hat = new([], () => figure.HatEquipId, id => figure.HatEquipId = (ushort)id);
        Hats = new(Hat, catalog);
        ShowLevels();
        ShowHats();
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
        advancedMode.PropertyChanged += OnAdvancedModeChanged;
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
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Level), nameof(ExperienceMarks))]
    public partial IReadOnlyList<double> LevelStarts { get; private set; } = [];

    /// <summary>The marks for the experience: the start of every level, and at the end the most that the figure can have.</summary>
    public IReadOnlyList<double> ExperienceMarks
        => [.. LevelStarts.SkipLast(1), SkylanderLevels.GetMaxExperience(LastGame, Figure.GiantsExperienceCap)];

    /// <inheritdoc/>
    public override LevelProgress Level
        => LevelProgress.Create(Figure.Level, Figure.Experience, LevelStarts, LevelStarts.Count < SkylanderLevels.MaxLevel ? LastGame : null);

    /// <summary>The game that the levels and hats end with.</summary>
    private SkylanderGame LastGame => AdvancedMode.IsOn ? NewestGame : Figure.Entry?.Game ?? NewestGame;

    /// <inheritdoc/>
    public override ObservableObject? GetPage(EditorPage page) => page switch
    {
        EditorPage.Hats => Hats,
        EditorPage.Challenges => Challenges,
        EditorPage.Quests when Quests.HasQuests => Quests,
        _ => base.GetPage(page),
    };

    /// <inheritdoc/>
    public override void RefreshPictures() => ShowHats();

    /// <inheritdoc/>
    public void Dispose() => AdvancedMode.PropertyChanged -= OnAdvancedModeChanged;

    private void ShowLevels()
        => LevelStarts = LevelProgress.GetLevelStarts(SkylanderLevels.GetMaxLevel(LastGame), level => SkylanderLevels.GetExperience(level, Figure.GiantsExperienceCap));

    // The hat that the figure wears is offered in any case.
    private void ShowHats()
    {
        var allHats = _catalog.GetHats();
        IReadOnlyList<FigureOption> hats = [.. _catalog.GetHats(LastGame).Union(allHats.Where(hat => hat.Id == Figure.HatEquipId))];
        Hat.Replace(hats);
        Hats.Replace(hats, hats.Count < allHats.Count ? LastGame : null);
    }

    private void OnAdvancedModeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AdvancedModeViewModel.IsOn))
            return;

        ShowLevels();
        ShowHats();
    }

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SkylanderFile.Experience))
            OnPropertyChanged(nameof(Level));
    }
}
