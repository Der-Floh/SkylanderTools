using System.Globalization;

using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Converters;

/// <summary>Turns the open figure into the <see cref="WindowIcon"/>, falling back to the app's icon.</summary>
public sealed class FigureToWindowIconConverter : IValueConverter
{
    private static readonly Uri AppIconUri = new("avares://SkylanderTools.Editor/Assets/icon.ico");

    public static FigureToWindowIconConverter Instance { get; } = new();

    /// <summary>Creates the icon from the picture of the bound figure, or from the app's icon while there is none.</summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        // Apps with a window have their pictures built in, so this picture never has to be waited for.
        if (value is FigureInfo figure && PictureCache.GetAsync(figure.Picture) is { IsCompletedSuccessfully: true, Result: { } picture })
            return new WindowIcon(picture);

        using var stream = AssetLoader.Open(AppIconUri);
        return new WindowIcon(stream);
    }

    /// <summary>Not supported - this converter is one-way.</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
