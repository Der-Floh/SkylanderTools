using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A quest of a figure: either a counter up to a goal, or just done or not done.</summary>
public sealed class QuestViewModel : ObservableObject
{
    private readonly Func<int> _read;
    private readonly Action<int> _write;

    /// <param name="figure">The figure that stores the progress.</param>
    /// <param name="property">The name of the property that holds the progress.</param>
    /// <param name="iconKey">The resource key of the quest's icon.</param>
    /// <param name="label">The quest's name.</param>
    /// <param name="maximum">The goal of a counter, or <see langword="null"/> for a quest without one.</param>
    /// <param name="read">Reads the progress.</param>
    /// <param name="write">Changes the progress.</param>
    public QuestViewModel(SkylanderFile figure, string property, string iconKey, string label, int? maximum, Func<int> read, Action<int> write)
    {
        IconKey = iconKey;
        Label = label;
        IsCounter = maximum is not null;
        Maximum = maximum ?? 1;
        _read = read;
        _write = write;
        figure.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == property)
                Refresh();
        };
    }

    public string IconKey { get; }

    public string Label { get; }

    /// <summary>Whether the quest counts towards a goal.</summary>
    public bool IsCounter { get; }

    /// <summary>The goal of a counter.</summary>
    public int Maximum { get; }

    /// <summary>The progress of a counter.</summary>
    public int Value
    {
        get => _read();
        set => _write(value);
    }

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
                return string.Create(CultureInfo.InvariantCulture, $"{Value:N0} / {Maximum:N0}");
            return IsComplete ? "Complete" : "Incomplete";
        }
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(Status));
    }
}
