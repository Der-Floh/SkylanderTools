using Avalonia;
using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Stacks the items of a navigation rail from the top, except for the last one, which sits at the bottom. In a low
/// window the items move together before any of them is cut off.</summary>
public sealed class RailPanel : Panel
{
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<RailPanel, double>(nameof(Spacing));

    static RailPanel() => AffectsMeasure<RailPanel>(SpacingProperty);

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    private IReadOnlyList<Control> Items => [.. Children.Where(child => child.IsVisible)];

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));

        var items = Items;
        var height = items.Sum(item => item.DesiredSize.Height) + (Math.Max(0, items.Count - 1) * Spacing);
        return new Size(items.Select(item => item.DesiredSize.Width).DefaultIfEmpty().Max(), Math.Min(height, availableSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var items = Items;
        if (items.Count == 0)
            return finalSize;

        var room = finalSize.Height - items.Sum(item => item.DesiredSize.Height);
        var spacing = Math.Clamp(room / Math.Max(1, items.Count - 1), 0, Spacing);
        var top = 0.0;
        foreach (var item in items)
        {
            var height = item.DesiredSize.Height;
            var y = item == items[^1] ? Math.Max(top, finalSize.Height - height) : top;
            item.Arrange(new Rect(0, y, finalSize.Width, height));
            top += height + spacing;
        }
        return finalSize;
    }
}
