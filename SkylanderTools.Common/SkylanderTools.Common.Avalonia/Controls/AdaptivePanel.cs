using Avalonia;
using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>A panel that has the class "narrow" while it isn't wider than its limit, for styles that arrange its content differently
/// then.</summary>
/// <remarks>Avalonia's container queries make every single control of the app follow the width, which takes seconds when a large page
/// is left.</remarks>
public sealed class AdaptivePanel : Panel
{
    public static readonly StyledProperty<double> NarrowWidthProperty = AvaloniaProperty.Register<AdaptivePanel, double>(nameof(NarrowWidth));

    private const string NarrowClass = "narrow";

    static AdaptivePanel() => AffectsMeasure<AdaptivePanel>(NarrowWidthProperty);

    /// <summary>The largest width at which the panel is narrow.</summary>
    public double NarrowWidth
    {
        get => GetValue(NarrowWidthProperty);
        set => SetValue(NarrowWidthProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Classes.Set(NarrowClass, availableSize.Width <= NarrowWidth);
        return base.MeasureOverride(availableSize);
    }
}
