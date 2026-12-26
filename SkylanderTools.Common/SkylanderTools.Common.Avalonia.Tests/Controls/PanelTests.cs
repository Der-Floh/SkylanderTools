using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class PanelTests
{
    [AvaloniaTheory]
    [InlineData(90, 1, 90)]
    [InlineData(210, 2, 100)]
    [InlineData(330, 3, 103.33)]
    [InlineData(1000, 4, 242.5)]
    public void TilePanel_FillsTheWidthWithEqualColumns(double width, int expectedColumns, double expectedTileWidth)
    {
        var panel = new TilePanel { MinTileWidth = 100, MaxColumns = 4, ColumnSpacing = 10, RowSpacing = 5, UseLayoutRounding = false };
        AddTiles(panel, 20, 40, 30, 10, 20);

        Arrange(panel, width, 1000);

        Assert.Equal(expectedColumns, panel.Children.Count(tile => tile.Bounds.Y == 0));
        Assert.All(panel.Children, tile => Assert.Equal(expectedTileWidth, tile.Bounds.Width, precision: 1));
        Assert.Equal(width, panel.Children[expectedColumns - 1].Bounds.Right, precision: 1);
    }

    [AvaloniaFact]
    public void TilePanel_MakesARowAsHighAsItsTallestTileAndSkipsHiddenOnes()
    {
        var panel = new TilePanel { MinTileWidth = 100, ColumnSpacing = 10, RowSpacing = 5 };
        AddTiles(panel, 20, 999, 40, 10);
        panel.Children[1].IsVisible = false;

        Arrange(panel, 210, 1000);

        Assert.Equal(55, panel.DesiredSize.Height);
        Assert.Equal(new Rect(110, 0, 100, 40), panel.Children[2].Bounds);
        Assert.Equal(new Rect(0, 45, 100, 10), panel.Children[3].Bounds);
    }

    [AvaloniaTheory]
    [InlineData(541, false)]
    [InlineData(540, true)]
    [InlineData(100, true)]
    public void AdaptivePanel_IsNarrowUpToItsLimit(double width, bool isNarrow)
    {
        var panel = new AdaptivePanel { NarrowWidth = 540 };
        var styled = new Border();
        panel.Children.Add(styled);
        panel.Styles.Add(new Style(selector => selector.OfType<AdaptivePanel>().Class("narrow").Descendant().OfType<Border>())
        {
            Setters = { new Setter(Layoutable.HeightProperty, 20.0) },
        });
        var window = new Window { Width = width, Height = 300, Content = panel };

        window.Show();

        Assert.Equal(isNarrow ? 20 : 300, styled.Bounds.Height);
        window.Width = isNarrow ? 600 : 500;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(isNarrow ? 300 : 20, styled.Bounds.Height);
        window.Close();
    }

    [AvaloniaFact]
    public void RailPanel_KeepsTheLastItemAtTheBottom()
    {
        var panel = new RailPanel { Spacing = 12 };
        AddTiles(panel, 56, 56, 56);

        Arrange(panel, 80, 500);

        Assert.Equal([0, 68, 444], panel.Children.Select(item => item.Bounds.Y));
    }

    [AvaloniaFact]
    public void RailPanel_MovesTheItemsTogetherInALowWindow()
    {
        var panel = new RailPanel { Spacing = 12 };
        AddTiles(panel, 56, 56, 56);

        Arrange(panel, 80, 172);

        Assert.Equal([0, 58, 116], panel.Children.Select(item => item.Bounds.Y));
    }

    [AvaloniaFact]
    public void TitleBarPanel_GivesTheFillingPartWhatIsLeft()
    {
        var panel = new TitleBarPanel { Spacing = 10 };
        panel.Children.AddRange([CreateBox(50), CreateBox(double.NaN), CreateBox(60), CreateBox(70)]);
        TitleBarPanel.SetPart(panel.Children[1], TitleBarPart.Fill);
        TitleBarPanel.SetPart(panel.Children[2], TitleBarPart.Trailing);
        TitleBarPanel.SetPart(panel.Children[3], TitleBarPart.Trailing);

        Arrange(panel, 400, 40);

        Assert.Equal([(0, 50), (60, 190), (260, 60), (330, 70)], panel.Children.Select(child => ((int)child.Bounds.X, (int)child.Bounds.Width)));
    }

    private static Border CreateBox(double width) => new() { Width = width, Height = 40 };

    private static void AddTiles(Panel panel, params double[] heights)
        => panel.Children.AddRange(heights.Select(height => new Border { Child = new Border { Height = height } }));

    private static void Arrange(Panel panel, double width, double height)
    {
        panel.Measure(new Size(width, height));
        panel.Arrange(new Rect(0, 0, width, panel is TilePanel ? panel.DesiredSize.Height : height));
    }
}
