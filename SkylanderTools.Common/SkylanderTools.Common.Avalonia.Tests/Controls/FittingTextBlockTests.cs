using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class FittingTextBlockTests
{
    [AvaloniaTheory]
    [InlineData("Scarecrow Booby Trap", 200, 1)]
    [InlineData("Scarecrow Booby Trap", 70, 2)]
    [InlineData("Abra-ca-STAB-bra", 100, 2)]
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

    [AvaloniaFact]
    public void Text_GrowsBackWhenThereIsRoomAgain()
    {
        var block = Show("Wishbladesplosion", 70);

        ((Window)block.Parent!).Width = 200;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(12, block.FontSize);
    }

    private static FittingTextBlock Show(string text, double width)
    {
        var block = new FittingTextBlock { Text = text, MaxFontSize = 12, TextWrapping = TextWrapping.Wrap };
        new Window { Width = width, Height = 100, Content = block }.Show();
        return block;
    }
}
