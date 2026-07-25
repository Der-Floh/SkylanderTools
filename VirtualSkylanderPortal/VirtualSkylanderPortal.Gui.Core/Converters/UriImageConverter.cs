using System.Collections.Concurrent;
using System.Globalization;

using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace VirtualSkylanderPortal.Gui.Core.Converters;

/// <summary>Loads an <c>avares://</c> image path into a cached <see cref="Bitmap"/>. Exposes a static
/// <see cref="Load"/> for the drag-preview code-behind.</summary>
public sealed class UriImageConverter : IValueConverter
{
    /// <summary>Shared instance for use as a static resource in XAML.</summary>
    public static readonly UriImageConverter Instance = new();

    private static readonly ConcurrentDictionary<string, WeakReference<Bitmap>> Cache = new();

    /// <summary>Loads the cached bitmap for the bound <c>avares://</c> path string.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string uriString && !string.IsNullOrWhiteSpace(uriString) ? Load(uriString) : null;

    /// <summary>Loads (and weakly caches) the bitmap at <paramref name="uriString"/>, or <see langword="null"/> if missing.</summary>
    public static Bitmap? Load(string uriString)
    {
        if (Cache.TryGetValue(uriString, out var weakRef) && weakRef.TryGetTarget(out var cached))
            return cached;

        try
        {
            var uri = new Uri(uriString);
            if (!AssetLoader.Exists(uri))
                return null;

            using var stream = AssetLoader.Open(uri);
            var bitmap = new Bitmap(stream);
            Cache[uriString] = new WeakReference<Bitmap>(bitmap);
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
