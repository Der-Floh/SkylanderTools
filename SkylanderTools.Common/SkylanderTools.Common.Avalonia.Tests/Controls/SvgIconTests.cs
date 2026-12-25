using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class SvgIconTests
{
    private const string SymbolsUri = "avares://SkylanderTools.Common.Avalonia/Assets/Symbols/";

    [AvaloniaFact]
    public void Icon_TakesTheTextColourAroundIt()
    {
        var icon = new SvgIcon { Path = SymbolsUri + "Types/Skylander.svg", Width = 40, Height = 40 };
        var window = new Window { Content = icon, Width = 40, Height = 40, Background = Brushes.White };
        TextElement.SetForeground(window, Brushes.Red);
        window.Show();

        Assert.Contains(Colors.Red, GetColors(window));

        TextElement.SetForeground(window, Brushes.Blue);
        var colors = GetColors(window);
        Assert.Contains(Colors.Blue, colors);
        Assert.DoesNotContain(Colors.Red, colors);
        window.Close();
    }

    [AvaloniaFact]
    public void Icon_KeepsTheColoursOfAnElement()
    {
        var icon = new SvgIcon { Path = SymbolsUri + "Elements/Fire.svg", Width = 40, Height = 40, Foreground = Brushes.Blue };
        var window = new Window { Content = icon, Width = 40, Height = 40, Background = Brushes.White };
        window.Show();

        Assert.DoesNotContain(Colors.Blue, GetColors(window));
        Assert.Contains(GetColors(window), color => color is { R: > 200, G: < 80, B: < 80 });
        window.Close();
    }

    private static unsafe HashSet<Color> GetColors(Window window)
    {
        using var frame = window.CaptureRenderedFrame()!;
        using var pixels = frame.Lock();
        var colors = new HashSet<Color>();
        for (var y = 0; y < pixels.Size.Height; y++)
        {
            var row = new ReadOnlySpan<uint>((byte*)pixels.Address + (y * pixels.RowBytes), pixels.Size.Width);
            foreach (var pixel in row)
                colors.Add(pixels.Format == PixelFormat.Rgba8888
                    ? Color.FromRgb((byte)pixel, (byte)(pixel >> 8), (byte)(pixel >> 16))
                    : Color.FromUInt32(pixel | 0xFF000000));
        }
        return colors;
    }
}
