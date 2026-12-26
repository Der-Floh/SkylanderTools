using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A timestamp of a figure, split into the date and the time that the fields edit.</summary>
/// <param name="label">What happened at that time, for example "First played".</param>
/// <param name="read">Reads the figure's value.</param>
/// <param name="write">Changes the figure's value.</param>
public sealed class TimestampViewModel(string label, Func<DateTime?> read, Action<DateTime?> write) : ObservableObject
{
    public string Label => label;

    public string DateLabel { get; } = $"{label} on";

    public string TimeLabel { get; } = $"{label} at";

    /// <summary>The timestamp as text, or "Never" if the figure has none.</summary>
    public string Display => read()?.ToString("MMM d, yyyy, H:mm", CultureInfo.InvariantCulture) ?? "Never";

    /// <summary>The date. Clearing it clears the whole timestamp.</summary>
    public DateTime? Date
    {
        get => read()?.Date;
        set => Write(value is { } date ? date.Date + (Time ?? TimeSpan.Zero) : null);
    }

    /// <summary>The time of day. Without a date it belongs to today.</summary>
    public TimeSpan? Time
    {
        get => read()?.TimeOfDay;
        set
        {
            if (value is { } time)
                Write((read()?.Date ?? DateTime.Today) + time);
        }
    }

    private void Write(DateTime? value)
    {
        if (value == read())
            return;

        write(value);
        OnPropertyChanged(nameof(Date));
        OnPropertyChanged(nameof(Time));
        OnPropertyChanged(nameof(Display));
    }
}
