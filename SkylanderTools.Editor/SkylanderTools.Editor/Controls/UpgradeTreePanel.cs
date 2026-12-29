using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

using static SkylanderTools.Editor.Controls.UpgradeTreePart;

namespace SkylanderTools.Editor.Controls;

/// <summary>Arranges an upgrade tree like the games do: first the base upgrades, then both paths beside each other, and then the special
/// upgrades. It grows to the right. Where it is too narrow for that it grows downwards, and has the class "vertical". Every part consists
/// of a <see cref="TextBlock"/> with its title and an <see cref="ItemsControl"/> with its upgrades, and <see cref="UpgradeTreeLines"/>
/// connect them.</summary>
public sealed class UpgradeTreePanel : Panel
{
    public static readonly AttachedProperty<UpgradeTreePart> PartProperty = AvaloniaProperty.RegisterAttached<UpgradeTreePanel, Control, UpgradeTreePart>("Part");

    public static readonly AttachedProperty<bool> IsLitProperty = AvaloniaProperty.RegisterAttached<UpgradeTreePanel, Control, bool>("IsLit");

    public static readonly StyledProperty<double> MinUpgradeWidthProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(MinUpgradeWidth));

    public static readonly StyledProperty<double> MaxUpgradeWidthProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(MaxUpgradeWidth), double.PositiveInfinity);

    public static readonly StyledProperty<double> MaxVerticalUpgradeWidthProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(MaxVerticalUpgradeWidth), double.PositiveInfinity);

    public static readonly StyledProperty<double> PictureSpacingProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(PictureSpacing));

    public static readonly StyledProperty<double> PathSpacingProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(PathSpacing));

    public static readonly StyledProperty<double> ForkLengthProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(ForkLength));

    public static readonly DirectProperty<UpgradeTreePanel, double> PictureWidthProperty = AvaloniaProperty.RegisterDirect<UpgradeTreePanel, double>(nameof(PictureWidth), panel => panel.PictureWidth);

    private const string VerticalClass = "vertical";
    private const string PictureClass = "picture";
    private const double ShareOfVerticalUpgrade = 0.25;

    private readonly Dictionary<Control, Rect> _places = [];
    private double _upgradeWidth;
    private bool _isVertical;

    static UpgradeTreePanel()
    {
        AffectsMeasure<UpgradeTreePanel>(MinUpgradeWidthProperty, MaxUpgradeWidthProperty, MaxVerticalUpgradeWidthProperty, PictureSpacingProperty, PathSpacingProperty, ForkLengthProperty);
        AffectsParentMeasure<UpgradeTreePanel>(PartProperty);
        ItemsControl.ItemCountProperty.Changed.AddClassHandler<ItemsControl>((upgrades, _) => (upgrades.Parent as UpgradeTreePanel)?.InvalidateMeasure());
        IsLitProperty.Changed.AddClassHandler<Control>((control, _) => control.FindAncestorOfType<UpgradeTreePanel>()?.InvalidateArrange());
    }

    /// <summary>The width that an upgrade needs at least. If there is less for each beside each other, the tree grows downwards.</summary>
    public double MinUpgradeWidth
    {
        get => GetValue(MinUpgradeWidthProperty);
        set => SetValue(MinUpgradeWidthProperty, value);
    }

    public double MaxUpgradeWidth
    {
        get => GetValue(MaxUpgradeWidthProperty);
        set => SetValue(MaxUpgradeWidthProperty, value);
    }

    /// <summary>How wide the picture of an upgrade is at most while the tree grows downwards, with its space around it.</summary>
    public double MaxVerticalUpgradeWidth
    {
        get => GetValue(MaxVerticalUpgradeWidthProperty);
        set => SetValue(MaxVerticalUpgradeWidthProperty, value);
    }

    /// <summary>The space between two pictures, which is part of the width of an upgrade.</summary>
    public double PictureSpacing
    {
        get => GetValue(PictureSpacingProperty);
        set => SetValue(PictureSpacingProperty, value);
    }

    /// <summary>The space between the paths.</summary>
    public double PathSpacing
    {
        get => GetValue(PathSpacingProperty);
        set => SetValue(PathSpacingProperty, value);
    }

    /// <summary>The space for the lines before and after the paths.</summary>
    public double ForkLength
    {
        get => GetValue(ForkLengthProperty);
        set => SetValue(ForkLengthProperty, value);
    }

    /// <summary>The width that the pictures have to have.</summary>
    public double PictureWidth
    {
        get;
        private set => SetAndRaise(PictureWidthProperty, ref field, value);
    }

    public static UpgradeTreePart GetPart(Control child) => child.GetValue(PartProperty);

    public static void SetPart(Control child, UpgradeTreePart value) => child.SetValue(PartProperty, value);

    /// <summary>Gets whether the line to a picture or to a path is lit.</summary>
    public static bool GetIsLit(Control control) => control.GetValue(IsLitProperty);

    public static void SetIsLit(Control control, bool value) => control.SetValue(IsLitProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        var share = (availableSize.Width - (2 * ForkLength)) / new[] { Base, PathA, SoulGem, ExtraAbility }.Sum(part => GetUpgrades(part).ItemCount);
        _isVertical = share < MinUpgradeWidth;
        _upgradeWidth = Math.Floor(_isVertical ? Math.Min(availableSize.Width * ShareOfVerticalUpgrade, MaxVerticalUpgradeWidth) : Math.Min(share, MaxUpgradeWidth));
        PictureWidth = _upgradeWidth - PictureSpacing;
        Classes.Set(VerticalClass, _isVertical);
        return _isVertical ? PlaceDownwards(availableSize.Width) : PlaceToTheRight();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var (child, place) in _places)
            child.Arrange(place);

        var lines = Children.OfType<UpgradeTreeLines>().Single();
        lines.Arrange(new Rect(finalSize));
        lines.Lines = [.. CreateLines()];
        return finalSize;
    }

    private Size PlaceToTheRight()
    {
        var titleHeight = Enum.GetValues<UpgradeTreePart>().Max(part => MeasureHeight(GetTitle(part), GetWidth(part)));
        var pathDistance = titleHeight + MeasureHeight(GetUpgrades(PathA), GetWidth(PathA)) + PathSpacing;

        var pathLeft = Place(Base, 0, pathDistance / 2).Right + ForkLength;
        var soulGemLeft = Place(PathA, pathLeft, 0).Right + ForkLength;
        var bottom = Place(PathB, pathLeft, pathDistance).Bottom;
        var extraAbilityLeft = Place(SoulGem, soulGemLeft, pathDistance / 2).Right;
        return new Size(Place(ExtraAbility, extraAbilityLeft, pathDistance / 2).Right, bottom);

        double GetWidth(UpgradeTreePart part) => GetUpgrades(part).ItemCount * _upgradeWidth;

        Rect Place(UpgradeTreePart part, double left, double top)
        {
            var (upgrades, width) = (GetUpgrades(part), GetWidth(part));
            _places[GetTitle(part)] = new Rect(left, top, width, titleHeight);
            return _places[upgrades] = new Rect(left, top + titleHeight, width, MeasureHeight(upgrades, width));
        }
    }

    // The pictures of the base and special upgrades are in the middle, with the titles to their left and the names to their right. The names
    // of the first path are to the left of its pictures, so that the paths mirror each other.
    private Size PlaceDownwards(double width)
    {
        var pathWidth = Math.Floor((width - PathSpacing) / 2);
        var pathTitleWidth = Math.Floor(pathWidth - ((_upgradeWidth + PictureSpacing) / 2));
        var middleLeft = Math.Floor((width - _upgradeWidth) / 2);

        var top = PlaceInTheMiddle(Base, 0);
        top = PlaceBesideEachOther(GetTitle(PathA), GetTitle(PathB), pathTitleWidth, top, minHeight: ForkLength);
        top = PlaceBesideEachOther(GetUpgrades(PathA), GetUpgrades(PathB), pathWidth, top);
        top = PlaceInTheMiddle(SoulGem, top + ForkLength);
        return new Size(width, PlaceInTheMiddle(ExtraAbility, top));

        double PlaceInTheMiddle(UpgradeTreePart part, double top)
        {
            var (title, upgrades) = (GetTitle(part), GetUpgrades(part));
            _places[upgrades] = new Rect(middleLeft, top, width - middleLeft, MeasureHeight(upgrades, width - middleLeft));
            _places[title] = _places[upgrades].WithX(0).WithWidth(middleLeft).WithHeight(_places[upgrades].Height / Math.Max(1, upgrades.ItemCount));
            title.Measure(_places[title].Size);
            return _places[upgrades].Bottom;
        }

        double PlaceBesideEachOther(Control left, Control right, double childWidth, double top, double minHeight = 0)
        {
            var height = Math.Max(minHeight, Math.Max(MeasureHeight(left, childWidth), MeasureHeight(right, childWidth)));
            _places[left] = new Rect(0, top, childWidth, height);
            _places[right] = new Rect(width - childWidth, top, childWidth, height);
            return top + height;
        }
    }

    private IEnumerable<UpgradeTreeLine> CreateLines()
    {
        var (middle, pathA, pathB) = (GetPictures(Base), GetPictures(PathA), GetPictures(PathB));
        List<Control> specials = [.. GetPictures(SoulGem), .. GetPictures(ExtraAbility)];

        foreach (var row in new[] { middle, pathA, pathB, specials })
        {
            foreach (var (picture, next) in row.Zip(row.Skip(1)))
                yield return new UpgradeTreeLine([GetEnd(picture), GetStart(next)], GetIsLit(next));
        }

        foreach (var (path, pictures) in new[] { (PathA, pathA), (PathB, pathB) })
        {
            var isPathLit = GetIsLit(GetUpgrades(path));
            yield return new UpgradeTreeLine(Bend(GetEnd(middle[^1]), GetStart(pictures[0]), GetEnd(middle[^1])), isPathLit);
            yield return new UpgradeTreeLine(Bend(GetStart(specials[0]), GetEnd(pictures[^1]), GetEnd(pictures[^1])), isPathLit && GetIsLit(specials[0]));
        }
    }

    // The part that leads across the paths always has the same distance from the pictures before it.
    private IReadOnlyList<Point> Bend(Point middle, Point path, Point before)
    {
        var distance = (ForkLength + PictureSpacing) / 2;
        return _isVertical
            ? [middle, middle.WithY(before.Y + distance), path.WithY(before.Y + distance), path]
            : [middle, middle.WithX(before.X + distance), path.WithX(before.X + distance), path];
    }

    private Point GetStart(Control picture) => _isVertical ? GetCenter(picture).WithY(GetBounds(picture).Top) : GetCenter(picture).WithX(GetBounds(picture).Left);

    private Point GetEnd(Control picture) => _isVertical ? GetCenter(picture).WithY(GetBounds(picture).Bottom) : GetCenter(picture).WithX(GetBounds(picture).Right);

    private Point GetCenter(Control picture)
    {
        var center = GetBounds(picture).Center;
        return new Point(Math.Round(center.X), Math.Round(center.Y));
    }

    private Rect GetBounds(Control picture) => new Rect(picture.Bounds.Size).TransformToAABB(picture.TransformToVisual(this)!.Value);

    private List<Control> GetPictures(UpgradeTreePart part) => [.. GetUpgrades(part).GetVisualDescendants().OfType<Control>().Where(control => control.Classes.Contains(PictureClass))];

    private TextBlock GetTitle(UpgradeTreePart part) => Children.OfType<TextBlock>().First(title => GetPart(title) == part);

    private ItemsControl GetUpgrades(UpgradeTreePart part) => Children.OfType<ItemsControl>().First(upgrades => GetPart(upgrades) == part);

    private static double MeasureHeight(Control child, double width)
    {
        child.Measure(new Size(width, double.PositiveInfinity));
        return child.DesiredSize.Height;
    }
}
