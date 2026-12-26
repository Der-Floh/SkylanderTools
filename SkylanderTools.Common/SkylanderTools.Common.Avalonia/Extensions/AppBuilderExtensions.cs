using Avalonia;

namespace SkylanderTools.Common.Avalonia.Extensions;

/// <summary>Helpers for the entry points of the apps.</summary>
public static class AppBuilderExtensions
{
    /// <summary>Sets up what the apps need on every platform.</summary>
    public static AppBuilder UseSkyDefaults(this AppBuilder builder)
        => builder
            .WithInterFont()
            // SVG images ignore the opacity of the controls around them unless it is applied with a layer.
            .With(new SkiaOptions { UseOpacitySaveLayer = true })
            .LogToTrace();
}
