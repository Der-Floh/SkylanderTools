using Avalonia;
using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Lays out its children in as many equal columns as fit, and makes every row as high as its tallest child.</summary>
public sealed class TilePanel : Panel
{
    public static readonly StyledProperty<double> MinTileWidthProperty = AvaloniaProperty.Register<TilePanel, double>(nameof(MinTileWidth), defaultValue: 200);

    public static readonly StyledProperty<int> MaxColumnsProperty = AvaloniaProperty.Register<TilePanel, int>(nameof(MaxColumns), defaultValue: int.MaxValue);

    public static readonly StyledProperty<double> ColumnSpacingProperty = AvaloniaProperty.Register<TilePanel, double>(nameof(ColumnSpacing));

    public static readonly StyledProperty<double> RowSpacingProperty = AvaloniaProperty.Register<TilePanel, double>(nameof(RowSpacing));

    static TilePanel() => AffectsMeasure<TilePanel>(MinTileWidthProperty, MaxColumnsProperty, ColumnSpacingProperty, RowSpacingProperty);

    /// <summary>The width that a tile needs at least. A panel that is narrower still gets one column.</summary>
    public double MinTileWidth
    {
        get => GetValue(MinTileWidthProperty);
        set => SetValue(MinTileWidthProperty, value);
    }

    public int MaxColumns
    {
        get => GetValue(MaxColumnsProperty);
        set => SetValue(MaxColumnsProperty, value);
    }

    public double ColumnSpacing
    {
        get => GetValue(ColumnSpacingProperty);
        set => SetValue(ColumnSpacingProperty, value);
    }

    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    /// <summary>How many columns there are right now.</summary>
    public int ColumnCount { get; private set; } = 1;

    protected override Size MeasureOverride(Size availableSize)
    {
        var columns = CountColumns(availableSize.Width);
        var tileWidth = double.IsInfinity(availableSize.Width) ? MinTileWidth : GetTileWidth(availableSize.Width, columns);
        foreach (var child in Children)
            child.Measure(new Size(tileWidth, double.PositiveInfinity));

        var rowHeights = GetRows(columns).Select(GetHeight).ToList();
        return new Size(
            (tileWidth * columns) + (ColumnSpacing * (columns - 1)),
            rowHeights.Sum() + (RowSpacing * Math.Max(0, rowHeights.Count - 1)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = ColumnCount = CountColumns(finalSize.Width);
        var tileWidth = GetTileWidth(finalSize.Width, columns);
        var top = 0.0;
        foreach (var row in GetRows(columns))
        {
            var height = GetHeight(row);
            for (var column = 0; column < row.Length; column++)
                row[column].Arrange(new Rect(column * (tileWidth + ColumnSpacing), top, tileWidth, height));
            top += height + RowSpacing;
        }
        return finalSize;
    }

    private int CountColumns(double width)
    {
        var fitting = double.IsInfinity(width) ? Children.Count : (int)((width + ColumnSpacing) / (MinTileWidth + ColumnSpacing));
        return Math.Clamp(fitting, 1, MaxColumns);
    }

    private double GetTileWidth(double width, int columns) => Math.Max(0, (width - (ColumnSpacing * (columns - 1))) / columns);

    private IEnumerable<Control[]> GetRows(int columns) => Children.Where(child => child.IsVisible).Chunk(columns);

    private static double GetHeight(Control[] row) => row.Max(child => child.DesiredSize.Height);
}
