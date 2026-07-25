using System.Globalization;

using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Turns a bound icon path into a <see cref="WindowIcon"/>, falling back to the app icon.</summary>
public sealed class IconPathToWindowIconConverter : IValueConverter
{
    private static readonly Uri DefaultIconUri = new("/Assets/icon.ico");

    /// <summary>Loads a window icon from the bound path, or the default app icon when absent.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string path && !string.IsNullOrEmpty(path))
        {
            var uri = new Uri(path);
            if (AssetLoader.Exists(uri))
            {
                using var iconStream = AssetLoader.Open(uri);
                return new WindowIcon(new Bitmap(iconStream));
            }
        }

        using var defaultStream = AssetLoader.Open(DefaultIconUri);
        return new WindowIcon(defaultStream);
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
