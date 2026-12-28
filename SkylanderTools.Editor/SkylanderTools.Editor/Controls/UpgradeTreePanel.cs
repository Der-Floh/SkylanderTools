using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace SkylanderTools.Editor.Controls;

/// <summary>Arranges an upgrade tree like the games do: the base upgrades, both paths above each other, and the special upgrades, with
/// lines between them. Where that doesn't fit, every part has a row of its own, and the panel has the class "stacked".</summary>
public sealed class UpgradeTreePanel : Panel
{
    public static readonly AttachedProperty<UpgradeTreePart> PartProperty = AvaloniaProperty.RegisterAttached<UpgradeTreePanel, Control, UpgradeTreePart>("Part");

    public static readonly AttachedProperty<int> UpgradeCountProperty = AvaloniaProperty.RegisterAttached<UpgradeTreePanel, Control, int>("UpgradeCount");

    public static readonly StyledProperty<double> MinUpgradeWidthProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(MinUpgradeWidth));

    public static readonly StyledProperty<double> MaxUpgradeWidthProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(MaxUpgradeWidth), double.PositiveInfinity);

    public static readonly StyledProperty<double> ForkWidthProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(ForkWidth));

    public static readonly StyledProperty<double> RowSpacingProperty = AvaloniaProperty.Register<UpgradeTreePanel, double>(nameof(RowSpacing));

    private const string StackedClass = "stacked";
    private const string PictureClass = "picture";

    private double _upgradeWidth;
    private bool _isStacked;

    static UpgradeTreePanel()
    {
        AffectsMeasure<UpgradeTreePanel>(MinUpgradeWidthProperty, MaxUpgradeWidthProperty, ForkWidthProperty, RowSpacingProperty);
        AffectsParentMeasure<UpgradeTreePanel>(PartProperty, UpgradeCountProperty);
    }

    /// <summary>The width that an upgrade needs at least. If the panel has less for each, it stacks its parts.</summary>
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

    /// <summary>The space for the lines on each side of the paths.</summary>
    public double ForkWidth
    {
        get => GetValue(ForkWidthProperty);
        set => SetValue(ForkWidthProperty, value);
    }

    /// <summary>The space between the paths, and between the parts while they are stacked.</summary>
    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    public static UpgradeTreePart GetPart(Control child) => child.GetValue(PartProperty);

    public static void SetPart(Control child, UpgradeTreePart value) => child.SetValue(PartProperty, value);

    /// <summary>Gets how many upgrades a part has.</summary>
    public static int GetUpgradeCount(Control child) => child.GetValue(UpgradeCountProperty);

    public static void SetUpgradeCount(Control child, int value) => child.SetValue(UpgradeCountProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = GetUpgradeCount(Find(UpgradeTreePart.Base)) + GetUpgradeCount(Find(UpgradeTreePart.PathA)) + GetUpgradeCount(Find(UpgradeTreePart.Specials));
        var width = (availableSize.Width - (2 * ForkWidth)) / count;
        _isStacked = width < MinUpgradeWidth;
        _upgradeWidth = Math.Floor(Math.Min(MaxUpgradeWidth, _isStacked ? availableSize.Width / Children.Max(GetUpgradeCount) : width));
        Classes.Set(StackedClass, _isStacked);

        foreach (var child in Children)
            child.Measure(new Size(GetWidth(child), double.PositiveInfinity));

        return _isStacked
            ? new Size(Children.Max(child => GetWidth(child)), Children.Where(IsStackable).Sum(child => child.DesiredSize.Height + RowSpacing) - RowSpacing)
            : new Size((count * _upgradeWidth) + (2 * ForkWidth), GetPathDistance() + Find(UpgradeTreePart.PathB).DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_isStacked)
            ArrangeStack();
        else
            ArrangeTree();
        return finalSize;
    }

    private void ArrangeStack()
    {
        var top = 0.0;
        foreach (var child in Children.Where(IsStackable))
        {
            Place(child, 0, top);
            top += child.DesiredSize.Height + RowSpacing;
        }
    }

    private void ArrangeTree()
    {
        var baseUpgrades = Find(UpgradeTreePart.Base);
        var pathA = Find(UpgradeTreePart.PathA);
        var distance = GetPathDistance();
        var pathLeft = GetWidth(baseUpgrades) + ForkWidth;
        var pathRight = pathLeft + GetWidth(pathA);

        Place(baseUpgrades, 0, distance / 2);
        Place(pathA, pathLeft, 0);
        Place(Find(UpgradeTreePart.PathB), pathLeft, distance);
        Place(Find(UpgradeTreePart.Specials), pathRight + ForkWidth, distance / 2);

        var linesTop = GetMiddleOfPictures(pathA);
        Find(UpgradeTreePart.Fork).Arrange(new Rect(pathLeft - ForkWidth, linesTop, ForkWidth, distance));
        Find(UpgradeTreePart.Merge).Arrange(new Rect(pathRight, linesTop, ForkWidth, distance));
    }

    private void Place(Control child, double left, double top) => child.Arrange(new Rect(left, top, GetWidth(child), child.DesiredSize.Height));

    private double GetWidth(Control child) => IsStackable(child) ? GetUpgradeCount(child) * _upgradeWidth : ForkWidth;

    private double GetPathDistance() => Find(UpgradeTreePart.PathA).DesiredSize.Height + RowSpacing;

    private Control Find(UpgradeTreePart part) => Children.First(child => GetPart(child) == part);

    private static bool IsStackable(Control child) => GetPart(child) is not (UpgradeTreePart.Fork or UpgradeTreePart.Merge);

    private static double GetMiddleOfPictures(Control part)
    {
        var picture = part.GetVisualDescendants().First(visual => visual.Classes.Contains(PictureClass));
        return picture.TranslatePoint(new Point(0, picture.Bounds.Height / 2), part)?.Y ?? 0;
    }
}
