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

    private string? _lines;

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
        _lines = TextAlignment is TextAlignment.Right && TextWrapping is not TextWrapping.NoWrap ? BreakIntoLines(availableSize.Width) : Text;
        return base.MeasureOverride(availableSize);
    }

    protected override TextLayout CreateTextLayout(string? text) => base.CreateTextLayout(_lines ?? text);

    // Avalonia aligns the space at the end of a line to the right as well, which leaves a gap after its last word.
    private string BreakIntoLines(double width)
    {
        var text = Text ?? string.Empty;
        var layout = new TextLayout(text, GetTypeface(), FontSize, foreground: null, textWrapping: TextWrapping, maxWidth: width);
        List<int> starts = [.. layout.TextLines.Select(line => line.FirstTextSourceIndex), text.Length];
        return string.Join('\n', starts.Zip(starts.Skip(1), (start, end) => text[start..end].TrimEnd()));
    }

    private double MeasureWidestWord(double fontSize)
    {
        var words = (Text ?? string.Empty).Replace("-", "- ", StringComparison.Ordinal).Split(' ');
        return words.Max(word => new TextLayout(word, GetTypeface(), fontSize, foreground: null).Width);
    }

    private Typeface GetTypeface() => new(FontFamily, FontStyle, FontWeight, FontStretch);
}
