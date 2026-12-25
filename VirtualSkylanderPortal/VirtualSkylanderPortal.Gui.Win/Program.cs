using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core;
using VirtualSkylanderPortal.RPCS3;

namespace VirtualSkylanderPortal.Gui.Win;

internal sealed class Program
{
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
        => services.AddSingleton<IVirtualPortal, Rpcs3VirtualPortal>();
}
