using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Portal.HidUsb;
using SkylanderTools.Common.Portal.LibUsb;
using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Editor.Gui.CrossPlatform.Desktop;

internal sealed class Program
{
    // Don't use Avalonia or SynchronizationContext-reliant APIs before BuildAvaloniaApp runs -
    // nothing is initialised yet.
    [STAThread]
    public static void Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by the visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBootstrap.Configure(AddUsbDrivers).UsePlatformDetect();

    private static void AddUsbDrivers(IServiceCollection services)
    {
        services.AddSingleton<IPortalDeviceTransport, HidPortalDeviceTransport>();
        services.AddSingleton<IPortalDeviceTransport, LibUsbPortalDeviceTransport>();
    }
}
