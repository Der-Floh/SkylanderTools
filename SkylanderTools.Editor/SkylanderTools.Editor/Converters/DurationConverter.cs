using System.Globalization;

using Avalonia.Data.Converters;

namespace SkylanderTools.Editor.Converters;

/// <summary>Shows a number of seconds as hours, minutes and seconds.</summary>
public sealed class DurationConverter : IValueConverter
{
    public static DurationConverter Instance { get; } = new();

    private const uint SecondsPerMinute = 60;
    private const uint SecondsPerHour = 3600;

    /// <summary>Returns the duration as text, or "No Data" for zero seconds.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is uint seconds and > 0
            ? $"{seconds / SecondsPerHour}h {seconds % SecondsPerHour / SecondsPerMinute:00}m {seconds % SecondsPerMinute:00}s"
            : "No Data";

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
