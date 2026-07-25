using System.Globalization;

using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SkylanderTools.Common.Avalonia.Converters;

/// <summary>Loads an <c>avares://</c> asset path bound as a string into a <see cref="Bitmap"/>.</summary>
public sealed class AssetPathToBitmapConverter : IValueConverter
{
    /// <summary>Loads the bitmap at the bound asset path, or <see langword="null"/> if missing/blank.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrEmpty(path))
            return null;

        var uri = new Uri(path);
        if (!AssetLoader.Exists(uri))
            return null;

        using var stream = AssetLoader.Open(uri);
        return new Bitmap(stream);
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
