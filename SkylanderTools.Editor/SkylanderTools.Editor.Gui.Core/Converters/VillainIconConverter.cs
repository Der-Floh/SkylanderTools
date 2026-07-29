using System.Globalization;

using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Assets;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Loads the villain artwork bitmap for a bound villain id, or <see langword="null"/> if none exists
/// (e.g. the empty "None" slot).</summary>
public sealed class VillainIconConverter : IValueConverter
{
    /// <summary>Loads the bitmap for the bound villain id.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int id || id == 0)
            return null;

        var uri = new Uri($"{SkyAssets.BaseUri}Villains/{id}.png");
        if (!AssetLoader.Exists(uri))
            return null;

        using var stream = AssetLoader.Open(uri);
        return new Bitmap(stream);
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
