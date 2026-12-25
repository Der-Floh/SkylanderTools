using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>A quest of a figure: either a counter up to a maximum, or just done or not done.</summary>
/// <param name="iconKey">The resource key of the quest's icon.</param>
/// <param name="label">The quest's name.</param>
/// <param name="maximum">The goal of a counter, or <see langword="null"/> for a quest without one.</param>
/// <param name="read">Reads the figure's progress.</param>
/// <param name="write">Changes the figure's progress.</param>
public sealed class QuestViewModel(string iconKey, string label, int? maximum, Func<int> read, Action<int> write) : ObservableObject
{
    /// <summary>The resource key of the quest's icon.</summary>
    public string IconKey => iconKey;

    /// <summary>The quest's name.</summary>
    public string Label => label;

    /// <summary>Whether the quest counts towards a goal.</summary>
    public bool IsCounter => maximum is not null;

    /// <summary>The goal of a counter.</summary>
    public int Maximum => maximum ?? 1;

    /// <summary>The progress of a counter.</summary>
    public int Value
    {
        get => read();
        set
        {
            if (value == read())
                return;

            write(value);
            Refresh();
        }
    }

    /// <summary>Whether a quest without a counter is done.</summary>
    public bool IsComplete
    {
        get => Value != 0;
        set => Value = value ? 1 : 0;
    }

    /// <summary>The progress as text.</summary>
    public string Status
    {
        get
        {
            if (IsCounter)
                return $"{Value} / {Maximum}";
            return IsComplete ? "Complete" : "Incomplete";
        }
    }

    /// <summary>Shows the figure's progress again after it was changed elsewhere.</summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(Status));
    }
}
