using Avalonia;
using Avalonia.Headless;

using SkylanderTools.Editor.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace SkylanderTools.Editor.Tests;

internal static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
