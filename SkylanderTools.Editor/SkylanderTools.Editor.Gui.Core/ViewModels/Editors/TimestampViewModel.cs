using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>A timestamp of a figure, split into the date and the time that the pickers edit.</summary>
/// <param name="read">Reads the figure's value.</param>
/// <param name="write">Changes the figure's value.</param>
public sealed class TimestampViewModel(Func<DateTime?> read, Action<DateTime?> write) : ObservableObject
{
    /// <summary>The timestamp as text, or "No Data" if the figure has none.</summary>
    public string Display => read()?.ToString("MMMM d, yyyy, h:mm tt", CultureInfo.InvariantCulture) ?? "No Data";

    /// <summary>The date. Clearing it clears the whole timestamp.</summary>
    public DateTimeOffset? Date
    {
        get => read() is { } value ? new DateTimeOffset(value.Date.Ticks, TimeSpan.Zero) : null;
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
