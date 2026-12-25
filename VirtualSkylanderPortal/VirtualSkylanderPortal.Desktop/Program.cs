using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Extensions;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Controller.Sdl3;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.RPCS3;

namespace VirtualSkylanderPortal.Desktop;

internal static class Program
{
    // Avalonia APIs can only be used once the app is running, not here.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // The designer looks for this method by its name.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(() => new App(AddDesktopServices))
            .UsePlatformDetect()
            .UseSkyDefaults();

    private static void AddDesktopServices(IServiceCollection services)
    {
        services.AddSingleton<IPictureStore, EmbeddedPictureStore>();
        services.AddSingleton<IVirtualPortal, Rpcs3VirtualPortal>();
        services.AddSingleton<IControllerService, Sdl3ControllerService>();
    }
}
