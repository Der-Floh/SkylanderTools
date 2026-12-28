using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A quest of a figure: either a counter up to a goal, or just done or not done.</summary>
public sealed class QuestViewModel : ObservableObject
{
    private readonly QuestEntry _quest;
    private readonly QuestCounter _counter;

    /// <param name="figure">The figure that stores the progress.</param>
    /// <param name="quest">The quest.</param>
    /// <param name="counter">Where the figure stores the progress.</param>
    /// <param name="symbol">The symbol of the figure's element.</param>
    public QuestViewModel(SkylanderFile figure, QuestEntry quest, QuestCounter counter, string? symbol)
    {
        _quest = quest;
        _counter = counter;
        Symbol = counter.IconKey is null ? symbol : null;
        figure.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == counter.Property)
                Refresh();
        };
    }

    public string? IconKey => _counter.IconKey;

    /// <summary>The path of a symbol to show instead of the icon.</summary>
    public string? Symbol { get; }

    public string? Label => _quest.DisplayName;

    /// <summary>What to do for the quest.</summary>
    public string? Description => _quest.Description;

    /// <summary>Whether the quest counts towards a goal.</summary>
    public bool IsCounter => _quest.Goal > 1;

    /// <summary>The goal of a counter.</summary>
    public int Maximum => _quest.Goal;

    /// <summary>The progress of a counter.</summary>
    public int Value
    {
        get => _counter.Read() / _quest.Scale;
        set => _counter.Write(value * _quest.Scale);
    }

    /// <summary>The progress of a counter as text.</summary>
    public string ValueText => Value.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Whether the goal is reached. Quests without a counter can be switched.</summary>
    public bool IsComplete
    {
        get => Value >= Maximum;
        set
        {
            if (!IsCounter)
                Value = value ? 1 : 0;
        }
    }

    /// <summary>The progress as text.</summary>
    public string Status
    {
        get
        {
            if (IsCounter)
                return string.Create(CultureInfo.InvariantCulture, $"{ValueText} / {Maximum:N0}");
            return IsComplete ? "Complete" : "Incomplete";
        }
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(ValueText));
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(Status));
    }
}
