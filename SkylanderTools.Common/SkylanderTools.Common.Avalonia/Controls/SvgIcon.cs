using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Svg.Skia;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Draws an SVG icon in the text colour of the control around it. Files with colours of their own keep them.</summary>
public sealed class SvgIcon : Control
{
    public static readonly StyledProperty<SvgIconSource?> SourceProperty = AvaloniaProperty.Register<SvgIcon, SvgIconSource?>(nameof(Source));

    public static readonly StyledProperty<string?> PathProperty = AvaloniaProperty.Register<SvgIcon, string?>(nameof(Path));

    public static readonly StyledProperty<bool> IsFilledProperty = AvaloniaProperty.Register<SvgIcon, bool>(nameof(IsFilled));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<SvgIcon>();

    private SvgImage? _outlined;
    private SvgImage? _filled;

    static SvgIcon() => AffectsRender<SvgIcon>(SourceProperty, PathProperty, IsFilledProperty, ForegroundProperty);

    public SvgIconSource? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>The file of a symbol that comes from the data instead of the icon resources.</summary>
    public string? Path
    {
        get => GetValue(PathProperty);
        set => SetValue(PathProperty, value);
    }

    /// <summary>Whether the filled form is shown, as it is while the control around the icon is active.</summary>
    public bool IsFilled
    {
        get => GetValue(IsFilledProperty);
        set => SetValue(IsFilledProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if ((IsFilled ? _filled ?? _outlined : _outlined) is not { Size: { Width: > 0, Height: > 0 } size } image)
            return;

        var drawn = size * Math.Min(Bounds.Width / size.Width, Bounds.Height / size.Height);
        context.DrawImage(image, new Rect(new Point((Bounds.Width - drawn.Width) / 2, (Bounds.Height - drawn.Height) / 2), drawn));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != SourceProperty && change.Property != PathProperty && change.Property != ForegroundProperty)
            return;

        var color = (Foreground as ISolidColorBrush)?.Color;
        _outlined = GetImage(Path ?? Source?.Outlined, color);
        _filled = GetImage(Source?.Filled, color);
    }

    private static SvgImage? GetImage(string? path, Color? color) => string.IsNullOrEmpty(path) ? null : SvgImageCache.Get(path, color);
}
