using System.Globalization;

using Avalonia.Data.Converters;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Gui.Core.Converters;

/// <summary>Turns a <see cref="SkyObject"/> or <see cref="SkyObjectEntry"/> into its figure icon bitmap,
/// falling back to the blank placeholder when the variant has no artwork.</summary>
public sealed class SkyObjectIconConverter : IValueConverter
{
    /// <summary>Returns the figure icon bitmap for the bound object/entry, or the blank placeholder.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var entry = value switch
        {
            SkyObject group => group.CurrentVariant,
            SkyObjectEntry single => single,
            _ => null,
        };

        var path = SkyAssets.ResolveIconPath(entry);
        return (path is null ? null : UriImageConverter.Load(path))
            ?? UriImageConverter.Load(SkyAssets.FallbackIconUri);
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
