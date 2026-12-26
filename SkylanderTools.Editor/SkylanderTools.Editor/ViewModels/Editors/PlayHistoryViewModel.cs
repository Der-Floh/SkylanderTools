using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>When and how long a figure was played with.</summary>
/// <param name="first">The first of the two timestamps that the figure stores.</param>
/// <param name="last">The second one.</param>
/// <param name="readSeconds">Reads how long the figure was on a portal.</param>
/// <param name="writeSeconds">Changes how long the figure was on a portal.</param>
/// <param name="advancedMode">Whether the values can be edited.</param>
/// <param name="defeatedEnemies">The counter of defeated enemies, for figures that have one.</param>
public sealed class PlayHistoryViewModel(
    TimestampViewModel first,
    TimestampViewModel last,
    Func<uint> readSeconds,
    Action<uint> writeSeconds,
    AdvancedModeViewModel advancedMode,
    QuestViewModel? defeatedEnemies = null) : ObservableObject
{
    public TimestampViewModel First => first;

    public TimestampViewModel Last => last;

    public AdvancedModeViewModel AdvancedMode => advancedMode;

    public QuestViewModel? DefeatedEnemies => defeatedEnemies;

    /// <summary>How long the figure was on a portal, in seconds.</summary>
    public uint SecondsOnPortal
    {
        get => readSeconds();
        set
        {
            if (value == readSeconds())
                return;

            writeSeconds(value);
            OnPropertyChanged();
        }
    }
}
