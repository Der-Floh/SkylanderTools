using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Controller.Sdl3;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core;
using VirtualSkylanderPortal.RPCS3;

namespace VirtualSkylanderPortal.Gui.CrossPlatform;

internal sealed class Program
{
    // Don't use Avalonia or SynchronizationContext-reliant APIs before BuildAvaloniaApp runs -
    // nothing is initialised yet.
    [STAThread]
    public static void Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by the visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(() => new App(AddPlatformServices))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    private static void AddPlatformServices(IServiceCollection services)
    {
        services.AddSingleton<IVirtualPortal, Rpcs3VirtualPortal>();
        services.AddSingleton<IControllerService, Sdl3ControllerService>();
    }
}
