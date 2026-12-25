using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;

using Material3.Avalonia;
using Material3.Avalonia.Colors;

using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Common.Avalonia.Accents;

/// <summary>The look of the apps: the Material 3 theme with their own colours, sizes and controls.</summary>
public sealed partial class SkyTheme : Styles
{
    private const string ElementColorPrefix = "ElementColor.";

    private readonly MaterialTheme _materialTheme;
    private readonly CompactStyles _compactStyles = new();
    private readonly Color _ownColor;

    public SkyTheme()
    {
        AvaloniaXamlLoader.Load(this);
        _materialTheme = this.OfType<MaterialTheme>().Single();
        _ownColor = _materialTheme.SeedColor;
    }

    public bool IsCompact
    {
        get => Contains(_compactStyles);
        set
        {
            if (value && !IsCompact)
                Add(_compactStyles);
            else if (!value)
                Remove(_compactStyles);
        }
    }

    /// <summary>The element whose colours are shown, or <see langword="null"/> for the apps' own.</summary>
    public SkylanderElement? Element
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            // The colours of the elements are strong ones, which the default variant would wash out.
            _materialTheme.SchemeVariant = value is null ? SchemeVariant.TonalSpot : SchemeVariant.Vibrant;
            _materialTheme.SeedColor = FindColor(value) ?? _ownColor;
        }
    }

    private Color? FindColor(SkylanderElement? element)
        => element is not null && Resources.TryGetResource(ElementColorPrefix + element, null, out var color) ? (Color?)color : null;
}
