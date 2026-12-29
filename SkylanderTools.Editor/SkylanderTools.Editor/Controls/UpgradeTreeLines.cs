using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SkylanderTools.Editor.Controls;

/// <summary>Draws the lines between the pictures of an <see cref="UpgradeTreePanel"/>.</summary>
public sealed class UpgradeTreeLines : Control
{
    public static readonly StyledProperty<IBrush?> StrokeProperty = AvaloniaProperty.Register<UpgradeTreeLines, IBrush?>(nameof(Stroke));

    public static readonly StyledProperty<IBrush?> LitStrokeProperty = AvaloniaProperty.Register<UpgradeTreeLines, IBrush?>(nameof(LitStroke));

    private const double Thickness = 2;
    private const double CornerRadius = 10;

    private IReadOnlyList<UpgradeTreeLine> _lines = [];

    static UpgradeTreeLines() => AffectsRender<UpgradeTreeLines>(StrokeProperty, LitStrokeProperty);

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    /// <summary>The colour of the lines to what the figure has.</summary>
    public IBrush? LitStroke
    {
        get => GetValue(LitStrokeProperty);
        set => SetValue(LitStrokeProperty, value);
    }

    public IReadOnlyList<UpgradeTreeLine> Lines
    {
        get => _lines;
        set
        {
            _lines = value;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        foreach (var line in _lines.OrderBy(line => line.IsLit))
            context.DrawGeometry(brush: null, new Pen(line.IsLit ? LitStroke : Stroke, Thickness), CreateGeometry(line.Points));
    }

    private static StreamGeometry CreateGeometry(IReadOnlyList<Point> points)
    {
        var geometry = new StreamGeometry();
        using var figure = geometry.Open();
        figure.BeginFigure(points[0], isFilled: false);
        if (points is [_, var branch, var corner, var end])
        {
            figure.LineTo(branch);
            figure.LineTo(MoveTowards(corner, branch));
            figure.QuadraticBezierTo(corner, MoveTowards(corner, end));
        }
        figure.LineTo(points[^1]);
        figure.EndFigure(isClosed: false);
        return geometry;
    }

    private static Point MoveTowards(Point start, Point target)
    {
        Vector way = target - start;
        return start + (way * Math.Min(1, CornerRadius / Math.Max(way.Length, double.Epsilon)));
    }
}
