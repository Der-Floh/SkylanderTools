using System.Globalization;

using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Styling;

namespace SkylanderTools.Common.Avalonia.Converters;

/// <summary>Resolves a bound resource-key string to the corresponding app resource.</summary>
public sealed class ResourceKeyConverter : IValueConverter
{
    public static ResourceKeyConverter Instance { get; } = new();

    /// <summary>Looks up the resource named by the bound key, or <see langword="null"/> if not found.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string key && Application.Current?.TryGetResource(key, ThemeVariant.Default, out var resource) == true ? resource : null;

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
