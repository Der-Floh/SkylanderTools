using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The Heroic Challenges of Spyro's Adventure and Giants, which every Skylander can complete.</summary>
public sealed class HeroicChallengesViewModel : ObservableObject
{
    public HeroicChallengesViewModel(SkylanderFile figure, IReadOnlyList<HeroicChallengeInfo> challenges, AdvancedModeViewModel advancedMode)
    {
        AdvancedMode = advancedMode;
        Challenges = [.. challenges.Select(challenge => new HeroicChallengeViewModel(figure, challenge))];
        foreach (var challenge in Challenges)
            challenge.PropertyChanged += (_, _) => Refresh();
    }

    public AdvancedModeViewModel AdvancedMode { get; }

    public IReadOnlyList<HeroicChallengeViewModel> Challenges { get; }

    public string Summary => $"{CompletedCount} of {Challenges.Count} completed";

    /// <summary>The share of completed challenges, from 0 to 1.</summary>
    public double CompletedShare => (double)CompletedCount / Challenges.Count;

    private int CompletedCount => Challenges.Count(challenge => challenge.IsComplete);

    private void Refresh()
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(CompletedShare));
    }
}
