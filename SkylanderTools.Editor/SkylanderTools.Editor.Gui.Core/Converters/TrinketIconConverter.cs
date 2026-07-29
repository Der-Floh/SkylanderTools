using System.Globalization;

using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Assets;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Loads the trinket artwork bitmap for a bound trinket id, or <see langword="null"/> if none exists.</summary>
public sealed class TrinketIconConverter : IValueConverter
{
    /// <summary>Loads the bitmap for the bound trinket id.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int id)
            return null;

        var uri = new Uri($"{SkyAssets.BaseUri}Trinkets/{id}.png");
        if (!AssetLoader.Exists(uri))
            return null;

        using var stream = AssetLoader.Open(uri);
        return new Bitmap(stream);
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
