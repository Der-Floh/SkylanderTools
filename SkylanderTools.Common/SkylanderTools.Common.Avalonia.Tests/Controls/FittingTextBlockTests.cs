using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class FittingTextBlockTests
{
    private static readonly FontFamily BundledFont = new("fonts:Inter#Inter");

    [AvaloniaTheory]
    [InlineData("Scarecrow Booby Trap", 200, 1)]
    [InlineData("Scarecrow Booby Trap", 70, 2)]
    [InlineData("Abra-ca-STAB-bra", 80, 2)]
    [InlineData("", 100, 1)]
    public void TextWhoseWordsFit_KeepsItsSize(string text, double width, int expectedLines)
    {
        var block = Show(text, width);

        Assert.Equal(12, block.FontSize);
        Assert.Equal(expectedLines, block.TextLayout.TextLines.Count);
    }

    [AvaloniaTheory]
    [InlineData("Wishbladesplosion", 1)]
    [InlineData("Photosynthesis Cannon", 2)]
    public void AWordThatIsTooWide_StaysInOneLine(string text, int expectedLines)
    {
        var block = Show(text, 60);
        var window = (Window)block.Parent!;

        Assert.InRange(block.FontSize, 6, 9);
        for (var width = 60.0; width <= 90; width += 0.25)
        {
            window.Width = width;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(expectedLines, block.TextLayout.TextLines.Count);
        }
    }

    [AvaloniaTheory]
    [InlineData("Nimbus", 14, 14, false)]
    [InlineData("SIR HOODINGTON", 10.5, 13.5, false)]
    [InlineData("Fernando the Magnificent One", 10, 10, true)]
    public void TextWithASingleLine_GetsSmallerAsAWhole_ButOnlySoFar(string text, double smallestSize, double largestSize, bool isCut)
    {
        var block = new FittingTextBlock { Text = text, MaxFontSize = 14, MinFontSize = 10, TextTrimming = TextTrimming.CharacterEllipsis };

        new Window { Width = 100, Height = 100, FontFamily = BundledFont, Content = block }.Show();

        Assert.InRange(block.FontSize, smallestSize, largestSize);
        Assert.Equal(isCut, Assert.Single(block.TextLayout.TextLines).HasCollapsed);
    }

    [AvaloniaFact]
    public void Text_GrowsBackWhenThereIsRoomAgain()
    {
        var block = Show("Wishbladesplosion", 70);

        ((Window)block.Parent!).Width = 200;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(12, block.FontSize);
    }

    [AvaloniaFact]
    public void LinesThatAreAlignedToTheRight_EndBelowEachOther()
    {
        var lines = Show("Shadowsbane Blade Dance", 80, TextAlignment.Right).TextLayout.TextLines;

        Assert.Equal(2, lines.Count);
        Assert.All(lines, line => Assert.Equal(80, line.Start + line.Width, tolerance: 0.01));
    }

    private static FittingTextBlock Show(string text, double width, TextAlignment alignment = TextAlignment.Left)
    {
        var block = new FittingTextBlock { Text = text, MaxFontSize = 12, TextWrapping = TextWrapping.Wrap, TextAlignment = alignment };
        new Window { Width = width, Height = 100, FontFamily = BundledFont, Content = block }.Show();
        return block;
    }
}
