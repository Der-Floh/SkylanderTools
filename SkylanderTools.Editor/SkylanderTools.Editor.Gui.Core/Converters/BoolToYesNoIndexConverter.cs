using System.Globalization;

using Avalonia.Data.Converters;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Bridges a boolean and a two-item ("Yes"/"No") dropdown: <see langword="true"/> maps to index 0,
/// <see langword="false"/> to index 1.</summary>
public sealed class BoolToYesNoIndexConverter : IValueConverter
{
    /// <summary>Converts the bound boolean to the dropdown's selected index.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? 0 : 1;

    /// <summary>Converts the dropdown's selected index back to a boolean.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is 0;
}
