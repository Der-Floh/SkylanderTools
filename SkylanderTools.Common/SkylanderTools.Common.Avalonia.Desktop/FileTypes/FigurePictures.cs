using SkiaSharp;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Draws the pictures of figures without the user interface, for file managers.</summary>
internal sealed class FigurePictures(IPictureStore store, ISkyAssetService assets, ISkyFileSerializer serializer)
{
    private const int PixelsToAverage = 4;

    private static readonly SKSamplingOptions Smooth = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    /// <summary>Finds the figure in a file.</summary>
    /// <returns>The figure, or <see langword="null"/> if the file isn't one or its figure has no picture of its own.</returns>
    public SkyObjectEntry? Identify(Stream file)
    {
        var data = new byte[SkyFile.FileSize + 1];
        return file.ReadAtLeast(data, data.Length, throwOnEndOfStream: false) == SkyFile.FileSize && serializer.Identify(data) is { } entry && Contains(entry)
            ? entry
            : null;
    }

    /// <summary>Whether a figure has a picture of its own.</summary>
    public bool Contains(SkyObjectEntry entry) => assets.GetFigurePicture(entry) != assets.GetFigurePicture(null);

    /// <summary>Draws a figure in the middle of a square.</summary>
    /// <param name="entry">The figure.</param>
    /// <param name="maxSize">The size of the square in pixels. It gets no larger than the picture.</param>
    public SKBitmap Draw(SkyObjectEntry entry, int maxSize)
    {
        using var figure = Load(assets.GetFigurePicture(entry));
        var size = Math.Min(maxSize, Math.Max(figure.Width, figure.Height));
        return Scale(figure, size);
    }

    /// <summary>Draws a figure in several sizes at once.</summary>
    public IReadOnlyList<SKBitmap> Draw(SkyObjectEntry entry, IEnumerable<int> sizes)
    {
        using var figure = Load(assets.GetFigurePicture(entry));
        return [.. sizes.Select(size => Scale(figure, size))];
    }

    // Tiny pictures only stay sharp if the last step averages whole pixels.
    private static SKBitmap Scale(SKImage picture, int size)
    {
        if (size * PixelsToAverage >= Math.Max(picture.Width, picture.Height))
            return DrawInSquare(picture, size);

        using var larger = DrawInSquare(picture, size * PixelsToAverage);
        using var image = SKImage.FromBitmap(larger);
        return DrawInSquare(image, size);
    }

    private static SKBitmap DrawInSquare(SKImage picture, int size)
    {
        var scale = (float)size / Math.Max(picture.Width, picture.Height);
        var (width, height) = (picture.Width * scale, picture.Height * scale);
        var square = new SKBitmap(size, size, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(square);
        canvas.Clear();
        canvas.DrawImage(picture, SKRect.Create((size - width) / 2, (size - height) / 2, width, height), Smooth);
        return square;
    }

    private SKImage Load(string name)
    {
        var layers = name.Split(PictureCache.LayerSeparator).Select(Decode).ToList();
        try
        {
            using var surface = SKSurface.Create(new SKImageInfo(layers[0].Width, layers[0].Height));
            foreach (var layer in layers)
                surface.Canvas.DrawImage(layer, SKPoint.Empty, SKSamplingOptions.Default);
            return surface.Snapshot();
        }
        finally
        {
            layers.ForEach(layer => layer.Dispose());
        }
    }

    // The store of a desktop app has its pictures inside, so it never has to wait.
    private SKImage Decode(string name)
    {
        using var stream = store.OpenAsync(name).AsTask().GetAwaiter().GetResult();
        return SKImage.FromEncodedData(stream) ?? throw new InvalidDataException($"The picture {name} can't be read.");
    }
}
