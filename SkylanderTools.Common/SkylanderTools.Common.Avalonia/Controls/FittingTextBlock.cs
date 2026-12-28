using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>A text block that makes its text smaller if a word is wider than the line. Any other text block cuts such a word in two.</summary>
public sealed class FittingTextBlock : TextBlock
{
    public static readonly StyledProperty<double> MaxFontSizeProperty = AvaloniaProperty.Register<FittingTextBlock, double>(nameof(MaxFontSize), defaultValue: 12);

    private const double MinFontSize = 6;
    private const double FontSizeStep = 0.5;
    private const double LayoutRounding = 1;

    static FittingTextBlock() => AffectsMeasure<FittingTextBlock>(MaxFontSizeProperty);

    /// <summary>The size of the text if all its words fit.</summary>
    public double MaxFontSize
    {
        get => GetValue(MaxFontSizeProperty);
        set => SetValue(MaxFontSizeProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var fontSize = MaxFontSize;
        while (fontSize > MinFontSize && MeasureWidestWord(fontSize) > availableSize.Width - LayoutRounding)
            fontSize -= FontSizeStep;
        FontSize = fontSize;
        return base.MeasureOverride(availableSize);
    }

    private double MeasureWidestWord(double fontSize)
    {
        var typeface = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
        var words = (Text ?? string.Empty).Replace("-", "- ", StringComparison.Ordinal).Split(' ');
        return words.Max(word => new TextLayout(word, typeface, fontSize, foreground: null).Width);
    }
}
