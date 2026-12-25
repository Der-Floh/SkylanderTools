using System.Globalization;

using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.Converters;

/// <summary>Turns the loaded figure into the <see cref="WindowIcon"/>, falling back to the app's icon.</summary>
public sealed class FigureToWindowIconConverter : IValueConverter
{
    private static readonly Uri AppIconUri = new("avares://SkylanderTools.Editor.Gui.Core/Assets/icon.ico");

    /// <summary>Loads the picture of the bound figure, or the app's icon while there is none.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        using var stream = AssetLoader.Open(value is FigureInfo figure ? new Uri(figure.IconPath) : AppIconUri);
        return value is FigureInfo ? new WindowIcon(new Bitmap(stream)) : new WindowIcon(stream);
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
