using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
#if NETSTANDARD2_0
using Avalonia.Data.Core.Plugins;
#endif
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;

using VirtualSkylanderPortal.Gui.Core.Views;

namespace VirtualSkylanderPortal.Gui.Core;

/// <summary>The virtual portal's Avalonia application: builds the DI container and shows the main window.</summary>
public partial class App : Application
{
    /// <summary>Set by each platform shell before startup to register its virtual portal backends.</summary>
    public static Action<IServiceCollection>? ConfigureShellServices { get; set; }

    /// <summary>The built application service provider.</summary>
    public static IServiceProvider Services { get; private set; } = null!;

    /// <inheritdoc/>
    public override void Initialize()
        => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        services.AddVirtualPortalGuiCore();
        ConfigureShellServices?.Invoke(services);
        Services = services.BuildServiceProvider();
        AppServiceProvider.Initialize(Services);

        SetupGlobalExceptionHandlers();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DisableAvaloniaDataAnnotationValidation();
            desktop.MainWindow = Services.GetRequiredService<MainWindow>();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void DisableAvaloniaDataAnnotationValidation()
    {
#if NETSTANDARD2_0
        // Avalonia 11 registers the DataAnnotations validator by default; remove it so our own
        // validation isn't doubled up. Avalonia 12 (net10.0) disables it by default - no-op there.
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
#endif
    }

    private static void SetupGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                Services.GetService<INotificationService>()?.ShowError(ex.Message);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Services.GetService<INotificationService>()?.ShowError(e.Exception.InnerException?.Message ?? e.Exception.Message);
            e.SetObserved();
        };
    }
}
