using System.Buffers.Binary;
using System.Globalization;

using SkiaSharp;

using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Makes the picture of a figure file for a file manager. The app then ends without showing up.</summary>
public static class PictureCommand
{
    /// <summary>Stands before the figure file, the picture to write and its size in pixels, as Linux desktops pass them. With nothing but a size,
    /// the figure file comes from the standard input and the pixels go to the standard output.</summary>
    public const string Option = "--thumbnail";

    private const int Success = 0;
    private const int Failure = 1;
    private const int LargestSize = 4096;

    /// <summary>Makes a picture if the arguments ask for one.</summary>
    /// <param name="args">The arguments the app was started with.</param>
    /// <param name="pictures">The pictures of the figures.</param>
    /// <returns>The exit code of the app, or <see langword="null"/> if the app should start as usual.</returns>
    public static int? Run(IReadOnlyList<string> args, IPictureStore pictures)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Count == 0 || args[0] != Option)
            return null;

        try
        {
            return args switch
            {
                [_, var filePath, var picturePath, var size] => WritePicture(filePath, picturePath, ParseSize(size), pictures),
                [_, var size] => WritePixels(Console.OpenStandardInput(), Console.OpenStandardOutput(), ParseSize(size), pictures),
                _ => Failure,
            };
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or FormatException)
        {
            Console.Error.WriteLine(ex.Message);
            return Failure;
        }
    }

    /// <summary>Writes the width of a square picture, followed by its pixels: blue, green, red and alpha, from the top left to the bottom right.</summary>
    internal static int WritePixels(Stream figure, Stream output, int size, IPictureStore pictures)
    {
        using var picture = Draw(figure, size, pictures);
        if (picture is null)
            return Failure;

        Span<byte> width = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(width, picture.Width);
        output.Write(width);
        output.Write(picture.GetPixelSpan());
        output.Flush();
        return Success;
    }

    private static int WritePicture(string filePath, string picturePath, int size, IPictureStore pictures)
    {
        using var figure = File.OpenRead(filePath);
        using var picture = Draw(figure, size, pictures);
        if (picture is null)
            return Failure;

        using var output = File.Create(picturePath);
        picture.Encode(output, SKEncodedImageFormat.Png, quality: 100);
        return Success;
    }

    private static SKBitmap? Draw(Stream figure, int size, IPictureStore pictures)
    {
        var data = new byte[SkyFile.FileSize + 1];
        if (figure.ReadAtLeast(data, data.Length, throwOnEndOfStream: false) != SkyFile.FileSize)
            return null;

        var drawing = new FigurePictures(pictures, new SkyAssetService(pictures));
        return new SkyFileSerializer(new SkylanderRepository()).Identify(data) is { } entry && drawing.Contains(entry) ? drawing.Draw(entry, size) : null;
    }

    private static int ParseSize(string size) => Math.Clamp(int.Parse(size, NumberStyles.None, CultureInfo.InvariantCulture), 1, LargestSize);
}
