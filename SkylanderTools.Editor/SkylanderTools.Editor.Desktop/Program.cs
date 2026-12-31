using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Desktop;
using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Portal.HidUsb;
using SkylanderTools.Common.Portal.LibUsb;
using SkylanderTools.Common.Portal.Transport;
using SkylanderTools.Editor.Assets;
using SkylanderTools.Editor.Extensions;

using Velopack;

namespace SkylanderTools.Editor.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Even before the setup, which may install an update first.
        if (PictureCommand.Run(args, EmbeddedPictureStore.Figures) is { } exitCode)
            return exitCode;

        // Has to come before the app: the setup starts the app for a moment while it installs, updates or removes it.
        BuildSetup().Run();
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    private static VelopackApp BuildSetup()
    {
        var setup = VelopackApp.Build();
        return OperatingSystem.IsWindows()
            ? setup
                .OnAfterInstallFastCallback(_ => ChangeFileType(fileType => fileType.UpdateAsync()))
                .OnBeforeUninstallFastCallback(_ => ChangeFileType(fileType => fileType.RemoveAsync()))
            : setup;
    }

    private static void ChangeFileType(Func<FileTypeViewModel, Task> change)
    {
        var services = new ServiceCollection().AddCommonAvaloniaServices().AddEditorServices();
        AddPlatformServices(services);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<ISettingsService>().LoadAsync().GetAwaiter().GetResult();
        change(provider.GetRequiredService<FileTypeViewModel>()).GetAwaiter().GetResult();
    }

    // The designer looks for this method by its name.
    public static AppBuilder BuildAvaloniaApp() => DesktopApp.Build(() => new App(AddPlatformServices), App.PackageName);

    private static void AddPlatformServices(IServiceCollection services)
    {
        services.AddDesktopServices(new EditorPictureStore()).AddFigureFileType();
        services.AddSingleton<IPortalDeviceTransport, HidPortalDeviceTransport>();
        services.AddSingleton<IPortalDeviceTransport, LibUsbPortalDeviceTransport>();
    }
}
