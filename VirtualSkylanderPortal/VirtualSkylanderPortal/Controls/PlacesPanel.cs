using Avalonia;
using Avalonia.Controls;

namespace VirtualSkylanderPortal.Controls;

/// <summary>Arranges the places of the portal as two by two in the middle of its picture, or in a row.</summary>
public sealed class PlacesPanel : Panel
{
    public static readonly StyledProperty<bool> IsRowProperty = AvaloniaProperty.Register<PlacesPanel, bool>(nameof(IsRow));

    public static readonly StyledProperty<double> PlaceSizeProperty = AvaloniaProperty.Register<PlacesPanel, double>(nameof(PlaceSize));

    // The picture of the portal, and how large a place and the gap between two of them are on it.
    private const double PictureSize = 360;
    private const double PictureGap = 10;
    private const double PicturePlaceSize = 110;

    private const double MinRowGap = 10;
    private const double MaxRowGap = 32;

    static PlacesPanel() => AffectsMeasure<PlacesPanel>(IsRowProperty, PlaceSizeProperty);

    public bool IsRow
    {
        get => GetValue(IsRowProperty);
        set => SetValue(IsRowProperty, value);
    }

    /// <summary>How large the places in a row are to be, if there is enough room. Otherwise, they depend on the width of the picture.</summary>
    public double PlaceSize
    {
        get => GetValue(PlaceSizeProperty);
        set => SetValue(PlaceSizeProperty, value);
    }

    /// <summary>The largest size at which all places still fit into the row.</summary>
    public double MaxPlaceSize => GetMaxPlaceSize(Bounds.Width);

    private int ColumnCount => IsRow ? Math.Max(1, Children.Count) : 2;

    protected override Size MeasureOverride(Size availableSize)
    {
        var (size, _) = GetSizes(availableSize.Width);
        foreach (var child in Children)
            child.Measure(new Size(size, size));
        return new Size(availableSize.Width, IsRow ? size : availableSize.Width);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (size, gap) = GetSizes(finalSize.Width);
        var step = size + gap;
        var left = (finalSize.Width + gap - (ColumnCount * step)) / 2;
        var top = (finalSize.Height + gap - (Children.Count / ColumnCount * step)) / 2;
        for (var index = 0; index < Children.Count; index++)
            Children[index].Arrange(new Rect(left + (index % ColumnCount * step), top + (index / ColumnCount * step), size, size));
        return finalSize;
    }

    private (double Size, double Gap) GetSizes(double width)
    {
        if (!IsRow)
            return (width * PicturePlaceSize / PictureSize, width * PictureGap / PictureSize);

        var maxSize = GetMaxPlaceSize(width);
        var size = Math.Min(PlaceSize, maxSize);
        return (size, Math.Min(maxSize - size + MinRowGap, MaxRowGap));
    }

    private double GetMaxPlaceSize(double width) => Math.Max(0, ((width + MinRowGap) / ColumnCount) - MinRowGap);
}
