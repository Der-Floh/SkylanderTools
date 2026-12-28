using System.Globalization;

using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace SkylanderTools.Editor.Converters;

/// <summary>Turns an RGB code of the catalog into a brush.</summary>
public sealed class ColorCodeConverter : IValueConverter
{
    public static ColorCodeConverter Instance { get; } = new();

    /// <summary>Returns the brush, or <see langword="null"/> without a code.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string code ? new ImmutableSolidColorBrush(Color.Parse(code)) : null;

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
