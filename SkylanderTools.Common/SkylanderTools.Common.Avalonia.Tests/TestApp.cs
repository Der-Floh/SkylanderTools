using Avalonia;
using Avalonia.Headless;

using SkylanderTools.Common.Avalonia.Accents;
using SkylanderTools.Common.Avalonia.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApp))]

namespace SkylanderTools.Common.Avalonia.Tests;

/// <summary>An empty app that looks like the real ones.</summary>
internal sealed class TestApp : Application
{
    public static SkyTheme Theme => Current!.Styles.OfType<SkyTheme>().Single();

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<TestApp>()
            .UseSkia()
            .UseHarfBuzz()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    public override void Initialize() => Styles.Add(new SkyTheme());
}
