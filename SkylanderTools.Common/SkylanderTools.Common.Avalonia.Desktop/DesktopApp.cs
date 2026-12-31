using System.Runtime.Versioning;

using Avalonia;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Avalonia.Desktop.Focus;
using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Extensions;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Avalonia.Service.FocusServ;
using SkylanderTools.Common.Avalonia.Service.SetupServ;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;

using Velopack.Locators;

namespace SkylanderTools.Common.Avalonia.Desktop;

/// <summary>What the desktop versions of both apps have in common.</summary>
public static class DesktopApp
{
    /// <summary>Sets up an app for Windows and Linux.</summary>
    /// <param name="createApp">Creates the app.</param>
    /// <param name="packageName">The name by which a Linux desktop finds the app menu entry that a window belongs to.</param>
    public static AppBuilder Build(Func<Application> createApp, string packageName)
        => AppBuilder.Configure(createApp)
            .UsePlatformDetect()
            .With(new X11PlatformOptions { WmClass = packageName })
#if DEBUG
            .WithDeveloperTools()
#endif
            .UseSkyDefaults();

    /// <summary>Registers the built-in pictures, the focus of windows, the updates from GitHub and what the running copy can do to install them
    /// and itself.</summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="pictures">The pictures that are built into the app.</param>
    public static IServiceCollection AddDesktopServices(this IServiceCollection services, IPictureStore pictures)
    {
        services.AddSingleton(pictures);
        services.AddSingleton<IWindowFocusService, WindowFocusService>();
        services.AddSingleton<FigurePictures>();
        if (OperatingSystem.IsWindows())
            services.AddSingleton<IDesktopWindows, Win32DesktopWindows>();
        else if (OperatingSystem.IsLinux())
            services.AddLinuxDesktop();

        services.AddSingleton<IUpdateService, GitHubUpdateService>();
        if (!VelopackLocator.IsCurrentSet || VelopackLocator.Current is not { CurrentlyInstalledVersion: not null } locator)
            return services;

        services.AddSingleton(locator);
        if (OperatingSystem.IsWindows())
            services.AddSingleton<IAppInstallation, VelopackAppInstallation>();
        else if (OperatingSystem.IsLinux())
            services.AddAppImage(locator);
        return services;
    }

    /// <summary>Lets the app register itself for .sky files. Comes after <see cref="AddDesktopServices"/>.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddFigureFileType(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
            services.AddWindowsFileType();
        else if (services.Any(service => service.ServiceType == typeof(AppImage)))
            services.AddSingleton<IFileTypeService, LinuxFileType>();
        return services;
    }

    [SupportedOSPlatform("windows")]
    private static void AddWindowsFileType(this IServiceCollection services)
    {
        var isInstalled = VelopackLocator.IsCurrentSet && VelopackLocator.Current is { CurrentlyInstalledVersion: not null, IsPortable: false };
        services.AddSingleton(provider => ExplorerSetup.Create(provider.GetRequiredService<AppInfo>(), isInstalled));
        services.AddSingleton<IWindowsShell, WindowsShell>();
        services.AddSingleton<ExplorerFolder>();
        services.AddSingleton(provider => new FigureFileRegistration(
            provider.GetRequiredService<AppInfo>(), provider.GetRequiredService<IWindowsShell>(), Registry.CurrentUser, Registry.LocalMachine));
        services.AddSingleton<FigureIcons>();
        services.AddSingleton<IFileTypeService, WindowsFileType>();
    }

    [SupportedOSPlatform("linux")]
    private static void AddLinuxDesktop(this IServiceCollection services)
    {
        services.AddSingleton<IDesktopWindows, X11DesktopWindows>();
        services.AddSingleton<ISystemTools, SystemTools>();
        services.AddSingleton(UserFolders.Current);
        if (CustomFileIcons.AreNeeded)
            services.AddSingleton<IFileIconService, CustomFileIcons>();
    }

    [SupportedOSPlatform("linux")]
    private static void AddAppImage(this IServiceCollection services, IVelopackLocator locator)
    {
        services.AddSingleton(new AppImage(locator.RootAppDir!, Path.GetFullPath(Path.Combine(locator.AppContentDir!, "..", ".."))));
        services.AddSingleton<IAppInstallation, AppImageInstallation>();
        services.AddSingleton<IAppSetup, AppImageSetup>();
    }
}
