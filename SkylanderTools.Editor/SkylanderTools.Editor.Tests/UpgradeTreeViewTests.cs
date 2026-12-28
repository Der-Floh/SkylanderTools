using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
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
    [InlineData(TestFigures.HotHead, 700)]
    [InlineData(TestFigures.BlastZoneTop, 560)]
    public void WideTree_LeadsFromTheBaseAcrossBothPathsToTheSoulGem(ushort characterId, double width)
    {
        var tree = Show(characterId, width);
        var (basic, pathA, pathB, specials) = (GetPictures(tree, UpgradeTreePart.Base), GetPictures(tree, UpgradeTreePart.PathA), GetPictures(tree, UpgradeTreePart.PathB), GetPictures(tree, UpgradeTreePart.Specials));
        var (fork, merge) = (GetBounds(tree, UpgradeTreePart.Fork), GetBounds(tree, UpgradeTreePart.Merge));

        Assert.All([basic, pathA, pathB, specials], row => Assert.Single(row.Select(picture => picture.Center.Y).Distinct()));
        Assert.Equal(pathA.Select(picture => picture.X), pathB.Select(picture => picture.X));
        Assert.Equal((pathA[0].Center.Y + pathB[0].Center.Y) / 2, basic[0].Center.Y, tolerance: 1);
        Assert.Equal(basic[0].Center.Y, specials[0].Center.Y);
        Assert.All([fork, merge], lines =>
        {
            Assert.Equal(pathA[0].Center.Y, lines.Top, tolerance: 1.5);
            Assert.Equal(pathB[0].Center.Y, lines.Bottom, tolerance: 1.5);
        });
        AssertConnects(fork, basic[^1], pathA[0]);
        AssertConnects(merge, pathA[^1], specials[0]);
    }

    [AvaloniaTheory]
    [InlineData(TestFigures.Spyro, 340)]
    [InlineData(TestFigures.HotHead, 560)]
    [InlineData(TestFigures.BlastZoneTop, 340)]
    public void NarrowTree_HasARowForEveryPart(ushort characterId, double width)
    {
        var tree = Show(characterId, width);
        var rows = new[] { UpgradeTreePart.Base, UpgradeTreePart.PathA, UpgradeTreePart.PathB, UpgradeTreePart.Specials }.Select(part => GetPictures(tree, part)).ToList();

        Assert.All(rows, row => Assert.Equal(rows[0][0].X, row[0].X));
        Assert.All(rows.Zip(rows.Skip(1)), neighbours => Assert.True(neighbours.First[0].Bottom < neighbours.Second[0].Top));
        Assert.All(rows.SelectMany(row => row), picture => Assert.InRange(picture.Right, 60, tree.Bounds.Width));
        Assert.All([UpgradeTreePart.Fork, UpgradeTreePart.Merge], part => Assert.False(Find(tree, part).IsVisible));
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

        var tree = Show(TestFigures.Spyro, 1200);

        Assert.Equal([null, pathA, pathB], tree.FindAncestorOfType<UpgradeTreeView>()!.GetVisualDescendants().OfType<ListBoxItem>().Select(ToolTip.GetTip));
        Assert.Equal([null, pathA, pathB], new[] { UpgradeTreePart.Base, UpgradeTreePart.PathA, UpgradeTreePart.PathB }.Select(part => ToolTip.GetTip(Find(tree, part).GetVisualDescendants().OfType<TextBlock>().First())));
    }

    private static void AssertConnects(Rect line, Rect left, Rect right)
    {
        Assert.InRange(left.Right - line.Left, 0, 2);
        Assert.InRange(line.Right - right.Left, 0, 2);
    }

    private static UpgradeTreePanel Show(ushort characterId, double width)
    {
        var view = new UpgradeTreeView { DataContext = new UpgradeTreeViewModel(TestFigures.Create<SkylanderFile>(characterId), TestFigures.Catalog) };
        new Window { Width = width, Height = 900, Content = view }.Show();
        return view.GetVisualDescendants().OfType<UpgradeTreePanel>().Single();
    }

    private static Control Find(UpgradeTreePanel tree, UpgradeTreePart part) => tree.Children.Single(child => UpgradeTreePanel.GetPart(child) == part);

    private static Rect GetBounds(UpgradeTreePanel tree, UpgradeTreePart part) => Find(tree, part).Bounds;

    private static List<Rect> GetPictures(UpgradeTreePanel tree, UpgradeTreePart part)
        => [.. Find(tree, part).GetVisualDescendants().OfType<Viewbox>().Select(picture => new Rect(picture.Bounds.Size).TransformToAABB(picture.TransformToVisual(tree)!.Value))];
}
