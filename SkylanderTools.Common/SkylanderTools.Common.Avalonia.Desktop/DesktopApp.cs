using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Extensions;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;

using Velopack.Locators;

namespace SkylanderTools.Common.Avalonia.Desktop;

/// <summary>What the desktop versions of both apps have in common.</summary>
public static class DesktopApp
{
    /// <summary>Sets up an app for Windows and Linux.</summary>
    /// <param name="createApp">Creates the app.</param>
    public static AppBuilder Build(Func<Application> createApp)
        => AppBuilder.Configure(createApp)
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .UseSkyDefaults();

    /// <summary>Registers the built-in pictures and the updates from GitHub.</summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="pictures">The pictures that are built into the app.</param>
    public static IServiceCollection AddDesktopServices(this IServiceCollection services, IPictureStore pictures)
    {
        services.AddSingleton(pictures);
        services.AddSingleton<IUpdateService, GitHubUpdateService>();
        if (OperatingSystem.IsWindows() && VelopackLocator.IsCurrentSet && VelopackLocator.Current.CurrentlyInstalledVersion is not null)
        {
            services.AddSingleton(VelopackLocator.Current);
            services.AddSingleton<IAppInstallation, VelopackAppInstallation>();
        }
        return services;
    }
}
