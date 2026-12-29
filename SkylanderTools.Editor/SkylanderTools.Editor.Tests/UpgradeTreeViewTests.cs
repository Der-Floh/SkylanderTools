using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Controls;
using SkylanderTools.Editor.ViewModels.Editors;
using SkylanderTools.Editor.Views;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class UpgradeTreeViewTests
{
    [AvaloniaTheory]
    [InlineData(TestFigures.Spyro, 846)]
    [InlineData(TestFigures.Spyro, 1200)]
    [InlineData(TestFigures.Chopscotch, 750)]
    [InlineData(TestFigures.BlastZoneTop, 560)]
    public void WideTree_GrowsToTheRight(ushort characterId, double width)
    {
        var tree = Show(characterId, width);
        var (basic, pathA, pathB, specials) = GetPictures(tree);

        Assert.All([basic, pathA, pathB, specials], row => Assert.Single(row.Select(picture => picture.Center.Y).Distinct()));
        Assert.Equal(pathA.Select(picture => picture.X), pathB.Select(picture => picture.X));
        Assert.Equal((pathA[0].Center.Y + pathB[0].Center.Y) / 2, basic[0].Center.Y, tolerance: 1);
        Assert.Equal(basic[0].Center.Y, specials[0].Center.Y);
        AssertRising([.. basic.Concat(pathA).Concat(specials).Select(picture => picture.X)]);
        AssertConnected(tree);
    }

    [AvaloniaTheory]
    [InlineData(TestFigures.Spyro, 340)]
    [InlineData(TestFigures.Chopscotch, 620)]
    [InlineData(TestFigures.BlastZoneTop, 340)]
    public void NarrowTree_GrowsDownwards(ushort characterId, double width)
    {
        var tree = Show(characterId, width);
        var (basic, pathA, pathB, specials) = GetPictures(tree);
        var middle = tree.Bounds.Width / 2;

        Assert.All(basic.Concat(specials), picture => Assert.Equal(middle, picture.Center.X, tolerance: 1));
        Assert.Equal(pathA.Select(picture => picture.Y), pathB.Select(picture => picture.Y));
        Assert.All(pathA.Zip(pathB), pictures => Assert.Equal(middle - pictures.First.Right, pictures.Second.X - middle, tolerance: 1));
        AssertRising([.. basic.Concat(pathA).Concat(specials).Select(picture => picture.Y)]);
        AssertConnected(tree);

        var texts = tree.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible && text.Text?.Length > 0).Select(text => GetBounds(tree, text)).ToList();
        Assert.All(texts, text => Assert.InRange(text.Right, 1, tree.Bounds.Width));
        Assert.All(texts, text => Assert.DoesNotContain(basic.Concat(pathA).Concat(pathB).Concat(specials), picture => picture.Intersects(text)));
    }

    [AvaloniaFact]
    public void Lines_AreLitUpToWhatTheFigureHas()
    {
        var tree = Show(TestFigures.Spyro, 1200);
        var upgrades = (UpgradeTreeViewModel)tree.DataContext!;
        Assert.Equal(0, CountLitLines());

        foreach (var slot in upgrades.Base.Slots)
            slot.ToggleCommand.Execute(null);
        Assert.Equal(3, CountLitLines());

        upgrades.PathB.Slots[0].ToggleCommand.Execute(null);
        Assert.Equal(4, CountLitLines());

        upgrades.SoulGem.Slots[0].ToggleCommand.Execute(null);
        Assert.Equal(5, CountLitLines());

        int CountLitLines()
        {
            Dispatcher.UIThread.RunJobs();
            return GetLines(tree).Count(line => line.IsLit);
        }
    }

    [AvaloniaTheory]
    [InlineData(TestFigures.Spyro, "Long Range Raze", "Flameball attacks travel farther.")]
    [InlineData(TestFigures.DonkeyKong, "Upgrade 1", null)]
    public void AnUpgrade_SaysWhatItDoes(ushort characterId, string name, string? description)
    {
        var upgrade = Show(characterId, 1200).GetVisualDescendants().OfType<Button>().First();

        ToolTip.SetIsOpen(upgrade, true);

        var texts = Assert.IsType<ToolTip>(ToolTip.GetTip(upgrade)).GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible).Select(text => text.Text);
        Assert.Equal(new[] { name, description }.OfType<string>(), texts);
        Assert.Equal((name, description), (AutomationProperties.GetName(upgrade), AutomationProperties.GetHelpText(upgrade)));
    }

    [AvaloniaFact]
    public void APath_SaysWhatItsUpgradesImprove()
    {
        const string pathA = "Further develop Spyro's Flameball attack.";
        const string pathB = "Further develop Spyro's Charging attack.";

        Assert.Equal([null, pathA, pathB, null, null], Show(TestFigures.Spyro, 1200).Children.OfType<TextBlock>().Select(ToolTip.GetTip));
    }

    private static void AssertRising(IReadOnlyList<double> positions) => Assert.All(positions.Zip(positions.Skip(1)), pair => Assert.True(pair.First < pair.Second));

    private static void AssertConnected(UpgradeTreePanel tree)
    {
        var (basic, pathA, pathB, specials) = GetPictures(tree);
        List<(Rect, Rect)> neighbours =
        [
            .. new[] { basic, pathA, pathB, specials }.SelectMany(row => row.Zip(row.Skip(1))),
            (basic[^1], pathA[0]), (basic[^1], pathB[0]), (pathA[^1], specials[0]), (pathB[^1], specials[0]),
        ];

        var lines = GetLines(tree);
        Assert.Equal(neighbours.Count, lines.Count);
        Assert.All(neighbours, pictures => Assert.Contains(lines, line => Touches(line, pictures.Item1) && Touches(line, pictures.Item2)));
    }

    private static bool Touches(UpgradeTreeLine line, Rect picture) => picture.Inflate(1).Contains(line.Points[0]) || picture.Inflate(1).Contains(line.Points[^1]);

    private static UpgradeTreePanel Show(ushort characterId, double width)
    {
        var view = new UpgradeTreeView { DataContext = new UpgradeTreeViewModel(TestFigures.Create<SkylanderFile>(characterId), TestFigures.Catalog) };
        new Window { Width = width, Height = 900, Content = view }.Show();
        return view.GetVisualDescendants().OfType<UpgradeTreePanel>().Single();
    }

    private static IReadOnlyList<UpgradeTreeLine> GetLines(UpgradeTreePanel tree) => tree.Children.OfType<UpgradeTreeLines>().Single().Lines;

    private static (List<Rect> Base, List<Rect> PathA, List<Rect> PathB, List<Rect> Specials) GetPictures(UpgradeTreePanel tree)
    {
        return (Get(UpgradeTreePart.Base), Get(UpgradeTreePart.PathA), Get(UpgradeTreePart.PathB), [.. Get(UpgradeTreePart.SoulGem), .. Get(UpgradeTreePart.ExtraAbility)]);

        List<Rect> Get(UpgradeTreePart part)
            => [.. tree.Children.OfType<ItemsControl>().Single(upgrades => UpgradeTreePanel.GetPart(upgrades) == part).GetVisualDescendants().OfType<Viewbox>().Select(picture => GetBounds(tree, picture))];
    }

    private static Rect GetBounds(UpgradeTreePanel tree, Visual visual) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(tree)!.Value);
}
