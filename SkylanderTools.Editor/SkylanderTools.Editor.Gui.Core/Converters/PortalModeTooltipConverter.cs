using System.Globalization;

using Avalonia.Data.Converters;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Chooses the portal-mode button tooltip based on whether portal support is available.</summary>
public sealed class PortalModeTooltipConverter : IValueConverter
{
    /// <summary>Returns the enabled tooltip when <paramref name="value"/> is <c>true</c>, else the unavailable message.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? "Toggle Portal Mode" : "Portal support isn't available in this build";

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
