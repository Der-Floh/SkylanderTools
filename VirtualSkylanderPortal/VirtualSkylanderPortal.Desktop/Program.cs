using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Desktop;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Controller.Sdl3;

using Velopack;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.RPCS3;

namespace VirtualSkylanderPortal.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Has to come first: the setup starts the app for a moment while it installs, updates or removes it.
        VelopackApp.Build().Run();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // The designer looks for this method by its name.
    public static AppBuilder BuildAvaloniaApp() => DesktopApp.Build(() => new App(AddPlatformServices), App.PackageName);

    private static void AddPlatformServices(IServiceCollection services)
    {
        services.AddDesktopServices(EmbeddedPictureStore.Figures);
        services.AddSingleton<IVirtualPortal, Rpcs3VirtualPortal>();
        services.AddSingleton<IControllerService, Sdl3ControllerService>();
    }
}
