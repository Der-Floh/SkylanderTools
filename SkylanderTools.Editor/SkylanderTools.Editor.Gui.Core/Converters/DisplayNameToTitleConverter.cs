using System.Globalization;

using Avalonia.Data.Converters;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Builds the window title from the loaded figure's display name, falling back to the app name.</summary>
public sealed class DisplayNameToTitleConverter : IValueConverter
{
    private const string BaseTitle = "Skylander Editor";

    /// <summary>Returns "<c>Skylander Editor - {name}</c>", or just the app name when no name is bound.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string name && !string.IsNullOrEmpty(name) ? $"{BaseTitle} - {name}" : BaseTitle;

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
