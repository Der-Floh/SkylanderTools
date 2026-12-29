using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using SkylanderTools.Editor.Views;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class WindowIconFactoryTests
{
    [AvaloniaTheory]
    [InlineData(1, 16, 24)]
    [InlineData(1.25, 20, 30)]
    [InlineData(1.5, 24, 36)]
    [InlineData(1.75, 28, 42)]
    [InlineData(2, 32, 48)]
    [InlineData(3.5, 56, 84)]
    public void CreateFile_HasTheSizesThatWindowsShows(double scale, params int[] sizes)
    {
        var icons = ReadIcons(CreatePicture(350, 350), scale);

        Assert.Equal(sizes, icons.Keys);
        Assert.All(icons, icon => Assert.Equal(new PixelSize(icon.Key, icon.Key), icon.Value.PixelSize));
    }

    [AvaloniaTheory]
    [InlineData(350, 175)]
    [InlineData(175, 350)]
    [InlineData(20, 10)]
    public void CreateFile_KeepsTheProportionsOfThePicture(int width, int height)
    {
        var icon = ReadIcons(CreatePicture(width, height), scale: 2)[48];

        Assert.Equal(255, GetOpacity(icon, 24, 24));
        Assert.Equal(width > height ? (255, 0) : (0, 255), (GetOpacity(icon, 2, 24), GetOpacity(icon, 24, 2)));
    }

    private static RenderTargetBitmap CreatePicture(int width, int height)
    {
        var picture = new RenderTargetBitmap(new PixelSize(width, height));
        using var context = picture.CreateDrawingContext();
        context.FillRectangle(Brushes.Orange, new Rect(picture.Size));
        return picture;
    }

    private static Dictionary<int, Bitmap> ReadIcons(Bitmap picture, double scale)
    {
        using var file = WindowIconFactory.CreateFile(picture, scale);
        using var reader = new BinaryReader(file);
        Assert.Equal((0, 1), (reader.ReadUInt16(), reader.ReadUInt16()));

        var icons = Enumerable.Range(0, reader.ReadUInt16()).Select(_ =>
        {
            var size = reader.ReadUInt16() & 0xFF;
            reader.ReadBytes(6);
            return (Size: size, Length: reader.ReadInt32(), Offset: reader.ReadInt32());
        }).ToList();
        return icons.ToDictionary(icon => icon.Size, icon =>
        {
            file.Position = icon.Offset;
            return new Bitmap(new MemoryStream(reader.ReadBytes(icon.Length)));
        });
    }

    private static byte GetOpacity(Bitmap icon, int x, int y)
    {
        using var pixel = new WriteableBitmap(new PixelSize(1, 1), icon.Dpi, PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using var buffer = pixel.Lock();
        icon.CopyPixels(new PixelRect(x, y, 1, 1), buffer.Address, buffer.RowBytes, buffer.RowBytes);
        return Marshal.ReadByte(buffer.Address, 3);
    }
}
