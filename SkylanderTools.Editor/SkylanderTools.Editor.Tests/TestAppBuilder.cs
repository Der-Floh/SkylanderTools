using Avalonia;
using Avalonia.Headless;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Editor.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace SkylanderTools.Editor.Tests;

internal static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(() => new App(services => services.AddSingleton<IAppDataStore, MemoryAppDataStore>()))
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
