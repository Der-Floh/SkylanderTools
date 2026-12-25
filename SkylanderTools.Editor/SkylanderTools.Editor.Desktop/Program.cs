using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Extensions;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Portal.HidUsb;
using SkylanderTools.Common.Portal.LibUsb;
using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Editor.Desktop;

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
        services.AddSingleton<IPortalDeviceTransport, HidPortalDeviceTransport>();
        services.AddSingleton<IPortalDeviceTransport, LibUsbPortalDeviceTransport>();
    }
}
