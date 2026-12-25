using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
#if NETSTANDARD2_0
using Avalonia.Data.Core.Plugins;
#endif
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Mvvm;

/// <summary>Base class of the apps. Builds the service container, shows the app's root view, reports
/// unexpected errors and releases every service on exit.</summary>
/// <param name="configurePlatformServices">Registers the services that only the current platform offers.</param>
public abstract class SkyApplication(Action<IServiceCollection>? configurePlatformServices) : Application
{
    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode)
            Start();

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Registers the services, view models and views of the app.</summary>
    protected abstract void ConfigureServices(IServiceCollection services);

    /// <summary>Creates the main window of the desktop app.</summary>
    protected abstract Window CreateMainWindow(IServiceProvider services);

    /// <summary>Creates the root view for platforms without windows, such as the browser.</summary>
    protected virtual Control CreateMainView(IServiceProvider services)
        => throw new NotSupportedException($"{GetType().FullName} can only run in a window.");

    /// <summary>Runs once the main window exists, with the arguments the app was started with.</summary>
    protected virtual void OnStarted(IServiceProvider services, IReadOnlyList<string> args) { }

    private void Start()
    {
        DisableDuplicateValidation();
        KeepDropdownSelections();
        var services = BuildServices();
        ReportUnexpectedErrors(services);

        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                var window = CreateMainWindow(services);
                desktop.MainWindow = window;
                desktop.Exit += (_, _) => services.Dispose();
                AttachTopLevel(services, window);
                OnStarted(services, desktop.Args ?? []);
                break;
            case ISingleViewApplicationLifetime singleView:
                // The browser attaches the view as soon as it is set.
                var view = CreateMainView(services);
                view.AttachedToVisualTree += (_, _) => AttachTopLevel(services, TopLevel.GetTopLevel(view)!);
                singleView.MainView = view;
                break;
        }
    }

    private ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddCommonAvaloniaServices();
        ConfigureServices(services);
        configurePlatformServices?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static void AttachTopLevel(IServiceProvider services, TopLevel topLevel)
    {
        services.GetRequiredService<ITopLevelProvider>().SetTopLevel(topLevel);
        services.GetRequiredService<INotificationService>().Setup(new WindowNotificationManager(topLevel));
    }

    private void ReportUnexpectedErrors(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());
        var notifications = services.GetRequiredService<INotificationService>();

        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            logger.LogError(e.Exception, "Unexpected error on the UI thread");
            notifications.ShowError(e.Exception.Message);
            e.Handled = true;
        };
        // Avalonia has harmless ones as well, for example without a D-Bus session on Linux.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            logger.LogError(e.Exception, "Unexpected error in a background task");
            e.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            logger.LogCritical(e.ExceptionObject as Exception, "The app is closing because of an unexpected error");
    }

    // Since Avalonia 12, a Ctrl+click on the selected entry of a dropdown empties it.
    private static void KeepDropdownSelections()
        => InputElement.PointerReleasedEvent.AddClassHandler<ComboBoxItem>(
            (item, e) => e.Handled |= item.IsSelected && e.KeyModifiers != KeyModifiers.None,
            RoutingStrategies.Tunnel);

    private static void DisableDuplicateValidation()
    {
#if NETSTANDARD2_0
        // Avalonia 11 validates data annotations on top of the MVVM toolkit. Avalonia 12 no longer does.
        foreach (var plugin in BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray())
            BindingPlugins.DataValidators.Remove(plugin);
#endif
    }
}
