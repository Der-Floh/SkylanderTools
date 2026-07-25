using System.Globalization;

using Avalonia.Data.Converters;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Picks the "last step" icon (the converter parameter) when the bound value is <c>true</c>,
/// otherwise the default right-arrow icon.</summary>
public sealed class ArrowIconConverter : IValueConverter
{
    /// <summary>Returns the parameter icon path when <paramref name="value"/> is <c>true</c>, else the default arrow.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true && parameter is string lastIconPath ? lastIconPath : "/Assets/Icons/arrow_right_alt.svg";

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
