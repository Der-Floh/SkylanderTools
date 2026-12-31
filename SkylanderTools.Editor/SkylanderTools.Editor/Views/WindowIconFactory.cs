using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using SkylanderTools.Common.Avalonia.Data;

namespace SkylanderTools.Editor.Views;

/// <summary>Turns pictures into window icons.</summary>
internal static class WindowIconFactory
{
    private const int LinuxSize = 128;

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
        var file = new MemoryStream();
        IconFile.Write(file, [.. TitleBarAndTaskbarSizes.Select(size => (int)Math.Ceiling(size * scale)).Select(size => (size, Save(picture, size)))]);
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
