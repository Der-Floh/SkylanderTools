using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

using SkylanderTools.Editor.Gui.Core.Display;
using SkylanderTools.Editor.Gui.Core.Utilities;
using SkylanderTools.Editor.Gui.Core.ViewModels;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a Skylander figure: hats, upgrades, heroic challenges, quests, stats and
/// timestamps.</summary>
public sealed partial class SkylanderEditorViewModel : FigureEditorViewModel
{
    private readonly ISkylanderRepository _repository;
    private bool _isLoading;

    /// <summary>The strongly-typed figure under edit.</summary>
    public SkylanderFile Figure { get; }

    [ObservableProperty]
    public partial IReadOnlyList<SkyHatEntry> Hats { get; set; } = [];

    [ObservableProperty]
    public partial SkyHatEntry? SelectedHat { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasQuests))]
    public partial IReadOnlyList<QuestDisplayRow> Quests { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<HeroicChallengeRow> HeroicChallengeRows { get; set; } = [];

    [ObservableProperty]
    public partial UpgradeTreeViewModel UpgradeSection { get; set; }

    /// <summary>Whether the figure has any account-wide quests to show.</summary>
    public bool HasQuests => Quests.Count != 0;

    /// <summary>The first-played timestamp formatted for the read-only display.</summary>
    public string FirstPlayedDisplay => StatFormat.Timestamp(Figure.FirstPlayed);

    /// <summary>The last-played timestamp formatted for the read-only display.</summary>
    public string LastPlayedDisplay => StatFormat.Timestamp(Figure.LastPlayed);

    /// <summary>The cumulative time-on-portal formatted for the read-only display.</summary>
    public string TimeOnPortalDisplay => StatFormat.Duration(Figure.TimeOnPortalSeconds);

    /// <summary>Creates the Skylander editor for <paramref name="figure"/>.</summary>
    public SkylanderEditorViewModel(SkylanderFile figure, ISkylanderRepository repository) : base(figure)
    {
        Figure = figure;
        _repository = repository;
        _isLoading = true;

        var entry = figure.Entry;
        var noHat = new SkyHatEntry { Id = 0, DisplayName = "No Hat" };
        Hats = [noHat, .. repository.GetAllHatEntries(entry?.Game)];
        SelectedHat = Hats.FirstOrDefault(h => h.Id == figure.HatEquipId) ?? Hats[0];
        _isLoading = false;

        Quests = QuestDisplayResolver.Resolve(entry, figure);
        HeroicChallengeRows = HeroicChallengeDisplayResolver.Resolve(figure.HeroicChallenges, repository);

        UpgradeSection = new UpgradeTreeViewModel(UpgradeTreeConfig.Resolve(entry, repository));
        UpgradeSection.Load(figure.UpgradesPurchased, figure.SkillPath);
        UpgradeSection.Changed += OnUpgradeSectionChanged;

        figure.PropertyChanged += OnFigurePropertyChanged;
    }

    /// <summary>The date component of the figure's first-played timestamp.</summary>
    public DateTimeOffset? FirstPlayedDate
    {
        get => DateTimeOffsetSplit.ExtractDate(Figure.FirstPlayed);
        set => Figure.FirstPlayed = DateTimeOffsetSplit.WithDate(Figure.FirstPlayed, value);
    }

    /// <summary>The time component of the figure's first-played timestamp.</summary>
    public TimeSpan? FirstPlayedTime
    {
        get => DateTimeOffsetSplit.ExtractTime(Figure.FirstPlayed);
        set => Figure.FirstPlayed = DateTimeOffsetSplit.WithTime(Figure.FirstPlayed, value);
    }

    /// <summary>The date component of the figure's last-played timestamp.</summary>
    public DateTimeOffset? LastPlayedDate
    {
        get => DateTimeOffsetSplit.ExtractDate(Figure.LastPlayed);
        set => Figure.LastPlayed = DateTimeOffsetSplit.WithDate(Figure.LastPlayed, value);
    }

    /// <summary>The time component of the figure's last-played timestamp.</summary>
    public TimeSpan? LastPlayedTime
    {
        get => DateTimeOffsetSplit.ExtractTime(Figure.LastPlayed);
        set => Figure.LastPlayed = DateTimeOffsetSplit.WithTime(Figure.LastPlayed, value);
    }

    partial void OnSelectedHatChanged(SkyHatEntry? value)
    {
        if (!_isLoading)
            Figure.HatEquipId = (ushort)(value?.Id ?? 0);
    }

    private void OnFigurePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(SkylanderFile.FirstPlayed):
                OnPropertyChanged(nameof(FirstPlayedDate));
                OnPropertyChanged(nameof(FirstPlayedTime));
                OnPropertyChanged(nameof(FirstPlayedDisplay));
                break;
            case nameof(SkylanderFile.LastPlayed):
                OnPropertyChanged(nameof(LastPlayedDate));
                OnPropertyChanged(nameof(LastPlayedTime));
                OnPropertyChanged(nameof(LastPlayedDisplay));
                break;
            case nameof(SkylanderFile.TimeOnPortalSeconds):
                OnPropertyChanged(nameof(TimeOnPortalDisplay));
                break;
        }

        RaiseChanged();
    }

    private void OnUpgradeSectionChanged()
    {
        Figure.SkillPath = UpgradeSection.SelectedSkillPath;
        Figure.UpgradesPurchased = UpgradeSection.UpgradesPurchased;
        RaiseChanged();
    }

    [RelayCommand]
    private void ToggleHeroicChallenge(HeroicChallengeRow row)
    {
        Figure.HeroicChallenges ^= 1UL << row.BitIndex;
        HeroicChallengeRows = HeroicChallengeDisplayResolver.Resolve(Figure.HeroicChallenges, _repository);
    }
}
