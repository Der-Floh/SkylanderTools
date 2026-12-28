namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class AppearanceSettings
{
    public const int DefaultScalePercent = 100;

    public AppTheme Theme { get; set; } = AppTheme.System;
    public AppColors Colors { get; set; } = AppColors.Teal;
    public UiDensity Density { get; set; } = UiDensity.Compact;
    public HatDesign HatDesign { get; set; } = HatDesign.Newest;

    /// <summary>How large the interface is drawn, in percent of its normal size.</summary>
    public int ScalePercent { get; set; } = DefaultScalePercent;
}
