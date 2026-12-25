using Avalonia;
using Avalonia.Headless;

using VirtualSkylanderPortal.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace VirtualSkylanderPortal.Tests;

internal static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
