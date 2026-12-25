using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Portal.HidUsb;
using SkylanderTools.Common.Portal.LibUsb;
using SkylanderTools.Common.Portal.Transport;
using SkylanderTools.Editor.Gui.Core;

namespace SkylanderTools.Editor.Gui.Win;

internal sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by the visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(() => new App(AddUsbDrivers))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    private static void AddUsbDrivers(IServiceCollection services)
    {
        services.AddSingleton<IPortalDeviceTransport, HidPortalDeviceTransport>();
        services.AddSingleton<IPortalDeviceTransport, LibUsbPortalDeviceTransport>();
    }
}
