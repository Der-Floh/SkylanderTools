using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Avalonia.Views;

namespace SkylanderTools.Common.Avalonia.Mvvm;

/// <summary>Base class of the apps. Builds the service container, gives the app its look and shows its content in a window or
/// in the browser, reports unexpected errors, and stores and releases everything on exit.</summary>
/// <param name="configurePlatformServices">Registers the services that only the current platform offers.</param>
public abstract class SkyApplication(Action<IServiceCollection>? configurePlatformServices) : Application
{
    /// <summary>The services of the running app, or <see langword="null"/> in the designer.</summary>
    protected IServiceProvider? Services { get; private set; }

    /// <summary>Stores changed settings right away, for a page that may be closed at any moment.</summary>
    public Task FlushSettingsAsync() => Services?.GetRequiredService<ISettingsService>().FlushAsync() ?? Task.CompletedTask;

    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode)
            Start();

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Registers the services and view models of the app.</summary>
    protected abstract void ConfigureServices(IServiceCollection services);

    /// <summary>Creates the content of the app, which looks the same in a window and in the browser.</summary>
    protected abstract Control CreateContent(IServiceProvider services);

    /// <summary>Creates the window of the desktop app, still without its content.</summary>
    protected abstract AppWindow CreateWindow(IServiceProvider services);

    /// <summary>Runs once the app is visible, with the arguments it was started with.</summary>
    protected virtual void OnStarted(IServiceProvider services, IReadOnlyList<string> args) { }

    private void Start()
    {
        KeepDropdownSelections();
        var services = BuildServices();
        Services = services;
        ReportUnexpectedErrors(services);
        PictureCache.Store = services.GetService<IPictureStore>();

        // Waiting is fine here: the settings are a small local file, and the window must not jump or change its colours.
        var settings = services.GetRequiredService<ISettingsService>();
        settings.LoadAsync().GetAwaiter().GetResult();
        services.GetRequiredService<IAppearanceService>().Apply(settings.Current.Appearance);

        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                var window = CreateWindow(services);
                window.Content = CreateContainer(services, desktop.Args ?? []);
                desktop.MainWindow = window;
                desktop.Exit += (_, _) => Stop(services);
                break;
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = CreateContainer(services, []);
                break;
        }
    }

    private static void Stop(ServiceProvider services)
    {
        services.GetRequiredService<ISettingsService>().FlushAsync().GetAwaiter().GetResult();
        services.GetRequiredService<IAppUpdater>().InstallIfReady();
        services.Dispose();
    }

    private ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddCommonAvaloniaServices();
        ConfigureServices(services);
        configurePlatformServices?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private AppContainer CreateContainer(IServiceProvider services, IReadOnlyList<string> args)
    {
        var container = ActivatorUtilities.CreateInstance<AppContainer>(services, CreateContent(services));
        container.Loaded += OnLoaded;
        return container;

        void OnLoaded(object? sender, RoutedEventArgs e)
        {
            container.Loaded -= OnLoaded;
            OnStarted(services, args);
            services.GetRequiredService<SetupViewModel>().OfferAtStart();
            _ = services.GetRequiredService<FileTypeViewModel>().UpdateAsync();
            _ = services.GetRequiredService<UpdateViewModel>().CheckAtStartAsync();
        }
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

    // A Ctrl+click on the selected entry of a dropdown empties it.
    private static void KeepDropdownSelections()
        => InputElement.PointerReleasedEvent.AddClassHandler<ComboBoxItem>(
            (item, e) => e.Handled |= item.IsSelected && e.KeyModifiers != KeyModifiers.None,
            RoutingStrategies.Tunnel);
}
