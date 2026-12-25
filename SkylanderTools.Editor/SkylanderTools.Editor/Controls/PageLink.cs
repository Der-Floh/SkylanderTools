using Avalonia;
using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Controls;

namespace SkylanderTools.Editor.Controls;

/// <summary>A card that leads to another page and sums up what is on it.</summary>
public sealed class PageLink : Button
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<PageLink, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SummaryProperty = AvaloniaProperty.Register<PageLink, string?>(nameof(Summary));

    public static readonly StyledProperty<SvgIconSource?> IconProperty = AvaloniaProperty.Register<PageLink, SvgIconSource?>(nameof(Icon));

    public static readonly StyledProperty<double?> ShareProperty = AvaloniaProperty.Register<PageLink, double?>(nameof(Share));

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Summary
    {
        get => GetValue(SummaryProperty);
        set => SetValue(SummaryProperty, value);
    }

    public SvgIconSource? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>How much of the page is done, from 0 to 1, or <see langword="null"/> if there is nothing to complete.</summary>
    public double? Share
    {
        get => GetValue(ShareProperty);
        set => SetValue(ShareProperty, value);
    }
}
