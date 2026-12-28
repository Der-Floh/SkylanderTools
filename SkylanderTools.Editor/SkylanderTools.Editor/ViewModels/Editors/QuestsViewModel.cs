using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The quests of every game that has some for a figure.</summary>
public sealed class QuestsViewModel : ObservableObject
{
    private readonly IReadOnlyList<QuestViewModel> _quests;

    public QuestsViewModel(SkylanderFile figure, IFigureCatalogService catalog, AdvancedModeViewModel advancedMode)
    {
        AdvancedMode = advancedMode;
        Groups = QuestGroupViewModel.CreateFor(figure, catalog);
        _quests = [.. Groups.SelectMany(group => group.Quests)];
        foreach (var quest in _quests)
            quest.PropertyChanged += (_, _) => Refresh();
    }

    public AdvancedModeViewModel AdvancedMode { get; }

    public IReadOnlyList<QuestGroupViewModel> Groups { get; }

    /// <summary>Whether there are any quests for this figure.</summary>
    public bool HasQuests => _quests.Count != 0;

    public string Summary => $"{CompletedCount} of {_quests.Count} completed";

    /// <summary>The share of completed quests, from 0 to 1.</summary>
    public double CompletedShare => HasQuests ? (double)CompletedCount / _quests.Count : 0;

    private int CompletedCount => _quests.Count(quest => quest.IsComplete);

    private void Refresh()
    {
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(CompletedShare));
    }
}
