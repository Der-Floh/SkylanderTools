using Avalonia;
using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Lays out a title bar in a row: content from the left, trailing parts at the right end, and one part in between
/// that takes what is left, so that a long text there is cut before anything else has to give way.</summary>
public sealed class TitleBarPanel : Panel
{
    public static readonly AttachedProperty<TitleBarPart> PartProperty =
        AvaloniaProperty.RegisterAttached<TitleBarPanel, Control, TitleBarPart>("Part");

    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<TitleBarPanel, double>(nameof(Spacing));

    static TitleBarPanel()
    {
        AffectsParentMeasure<TitleBarPanel>(PartProperty);
        AffectsMeasure<TitleBarPanel>(SpacingProperty);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    private IEnumerable<Control> VisibleChildren => Children.Where(child => child.IsVisible);

    public static TitleBarPart GetPart(Control control) => control.GetValue(PartProperty);

    public static void SetPart(Control control, TitleBarPart value) => control.SetValue(PartProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0.0;
        var height = 0.0;
        foreach (var child in VisibleChildren.OrderBy(child => GetPart(child) == TitleBarPart.Fill))
        {
            child.Measure(new Size(Math.Max(0, availableSize.Width - width), availableSize.Height));
            width += child.DesiredSize.Width + Spacing;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new Size(Math.Min(availableSize.Width, Math.Max(0, width - Spacing)), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var right = finalSize.Width;
        foreach (var child in VisibleChildren.Where(child => GetPart(child) == TitleBarPart.Trailing).Reverse())
        {
            right -= child.DesiredSize.Width;
            child.Arrange(new Rect(right, 0, child.DesiredSize.Width, finalSize.Height));
            right -= Spacing;
        }

        var left = 0.0;
        foreach (var child in VisibleChildren.Where(child => GetPart(child) != TitleBarPart.Trailing))
        {
            var width = GetPart(child) == TitleBarPart.Fill ? Math.Max(0, right - left) : child.DesiredSize.Width;
            child.Arrange(new Rect(left, 0, width, finalSize.Height));
            left += width + Spacing;
        }
        return finalSize;
    }
}
