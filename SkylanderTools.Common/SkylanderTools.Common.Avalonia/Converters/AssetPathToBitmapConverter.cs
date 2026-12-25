using System.Collections.Concurrent;
using System.Globalization;

using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SkylanderTools.Common.Avalonia.Converters;

/// <summary>Loads the <c>avares://</c> path of a picture into a <see cref="Bitmap"/>. Pictures stay cached
/// while they are shown somewhere.</summary>
public sealed class AssetPathToBitmapConverter : IValueConverter
{
    private static readonly ConcurrentDictionary<string, WeakReference<Bitmap>> Cache = new();

    /// <summary>Loads the bitmap at the bound path, or <see langword="null"/> if there is none.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string { Length: > 0 } path ? Load(path) : null;

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static Bitmap? Load(string path)
    {
        if (Cache.TryGetValue(path, out var reference) && reference.TryGetTarget(out var cached))
            return cached;

        var uri = new Uri(path);
        if (!AssetLoader.Exists(uri))
            return null;

        using var stream = AssetLoader.Open(uri);
        var bitmap = new Bitmap(stream);
        Cache[path] = new WeakReference<Bitmap>(bitmap);
        return bitmap;
    }
}
