using Avalonia;
using Avalonia.Styling;

using SkylanderTools.Common.Avalonia.Accents;
using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Common.Avalonia.Service.AppearanceServ;

public sealed class AppearanceService : IAppearanceService
{
    private const double PercentPerScale = 100;

    private AppColors _colors;
    private SkylanderElement? _element;

    public event EventHandler? ScaleChanged;

    public event EventHandler? HatDesignChanged;

    public double Scale { get; private set; } = 1;

    public HatDesign HatDesign { get; private set; }

    private static SkyTheme? Theme => Application.Current?.Styles.OfType<SkyTheme>().FirstOrDefault();

    public void Apply(AppearanceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (Application.Current is { } application)
            application.RequestedThemeVariant = ToThemeVariant(settings.Theme);
        if (Theme is { } theme)
            theme.IsCompact = settings.Density == UiDensity.Compact;

        _colors = settings.Colors;
        ApplyColors();
        ApplyScale(settings.ScalePercent / PercentPerScale);
        ApplyHatDesign(settings.HatDesign);
    }

    public void SetElement(SkylanderElement? element)
    {
        _element = element;
        ApplyColors();
    }

    private void ApplyColors()
    {
        if (Theme is { } theme)
            theme.Element = _colors == AppColors.Element ? _element : null;
    }

    private void ApplyScale(double scale)
    {
        if (scale.Equals(Scale))
            return;

        Scale = scale;
        ScaleChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyHatDesign(HatDesign design)
    {
        if (design == HatDesign)
            return;

        HatDesign = design;
        HatDesignChanged?.Invoke(this, EventArgs.Empty);
    }

    private static ThemeVariant ToThemeVariant(AppTheme theme) => theme switch
    {
        AppTheme.System => ThemeVariant.Default,
        AppTheme.Light => ThemeVariant.Light,
        AppTheme.Dark => ThemeVariant.Dark,
        _ => throw new NotSupportedException($"Unsupported theme: {theme}"),
    };
}
