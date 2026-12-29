using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace SkylanderTools.Editor.Views;

/// <summary>Turns pictures into window icons.</summary>
internal static class WindowIconFactory
{
    private const int LinuxSize = 128;
    private const int HeaderLength = 6;
    private const int EntryLength = 16;
    private const ushort IconType = 1;
    private const ushort ColourPlanes = 1;
    private const ushort BitsPerPixel = 32;

    private static readonly int[] TitleBarAndTaskbarSizes = [16, 24];

    /// <summary>Creates the icon. Windows would only leave out pixels to make a picture smaller, so it gets one with exactly the sizes that
    /// it shows.</summary>
    /// <param name="picture">The picture for the icon.</param>
    /// <param name="scale">The scale of the display.</param>
    public static WindowIcon Create(Bitmap picture, double scale)
        => new(OperatingSystem.IsWindows() ? CreateFile(picture, scale) : new MemoryStream(Save(picture, LinuxSize)));

    /// <summary>Creates an icon file for Windows.</summary>
    /// <param name="picture">The picture for the icon.</param>
    /// <param name="scale">The scale of the display.</param>
    internal static MemoryStream CreateFile(Bitmap picture, double scale)
    {
        var images = TitleBarAndTaskbarSizes.Select(size => (int)Math.Ceiling(size * scale)).Select(size => (Size: (byte)size, Content: Save(picture, size))).ToList();
        var file = new MemoryStream();
        var writer = new BinaryWriter(file);
        writer.Write((ushort)0);
        writer.Write(IconType);
        writer.Write((ushort)images.Count);

        var offset = HeaderLength + EntryLength * images.Count;
        foreach (var (size, content) in images)
        {
            writer.Write(size);
            writer.Write(size);
            writer.Write((ushort)0);
            writer.Write(ColourPlanes);
            writer.Write(BitsPerPixel);
            writer.Write(content.Length);
            writer.Write(offset);
            offset += content.Length;
        }
        foreach (var (_, content) in images)
            writer.Write(content);

        file.Position = 0;
        return file;
    }

    private static byte[] Save(Bitmap picture, int size)
    {
        using var scaled = Scale(picture, size);
        using var file = new MemoryStream();
        scaled.Save(file, PngBitmapEncoderOptions.Default);
        return file.ToArray();
    }

    // Halving a picture step by step keeps it sharper than making it a lot smaller at once.
    private static RenderTargetBitmap Scale(Bitmap picture, int size)
    {
        if (picture.PixelSize.Width <= size * 2)
            return Draw(picture, size);

        using var larger = Scale(picture, size * 2);
        return Draw(larger, size);
    }

    private static RenderTargetBitmap Draw(Bitmap picture, int size)
    {
        var target = new RenderTargetBitmap(new PixelSize(size, size));
        var area = new Rect(target.Size);
        using var context = target.CreateDrawingContext();
        using var options = context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality });
        context.DrawImage(picture, area.CenterRect(new Rect(Stretch.Uniform.CalculateSize(area.Size, picture.Size))));
        return target;
    }
}
