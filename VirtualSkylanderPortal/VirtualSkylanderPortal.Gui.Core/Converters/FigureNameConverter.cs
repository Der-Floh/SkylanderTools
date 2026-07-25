using System.Globalization;

using Avalonia.Data.Converters;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.Display;

namespace VirtualSkylanderPortal.Gui.Core.Converters;

/// <summary>Turns a <see cref="SkyObjectEntry"/> into its display name via <see cref="FigureNameResolver"/>.</summary>
public sealed class FigureNameConverter : IValueConverter
{
    /// <summary>Returns the display name for the bound catalog entry.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => FigureNameResolver.Resolve(value as SkyObjectEntry);

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
