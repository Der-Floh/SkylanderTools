using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
#if NETSTANDARD2_0
using Avalonia.Data.Core.Plugins;
#endif
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

using SkylanderTools.Editor.Gui.Core.ViewModels;
using SkylanderTools.Editor.Gui.Core.Views;

namespace SkylanderTools.Editor.Gui.Core;

/// <summary>The editor's Avalonia application: builds the DI container and shows the main window.</summary>
public partial class App : Application
{
    /// <summary>Set by each platform shell before startup to register its platform-specific USB
    /// transports. Left null where no portal support exists (e.g. the browser head).</summary>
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
        services.AddEditorGuiCore();
        ConfigureShellServices?.Invoke(services);
        Services = services.BuildServiceProvider();
        AppServiceProvider.Initialize(Services);

        SetupGlobalExceptionHandlers();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DisableAvaloniaDataAnnotationValidation();
            desktop.MainWindow = Services.GetRequiredService<MainWindow>();

            var filePath = desktop.Args?.FirstOrDefault();
            if (filePath is not null)
                _ = LoadArgFileAsync(filePath);
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            DisableAvaloniaDataAnnotationValidation();
            singleView.MainView = CreateSingleView();
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Routes a command-line file path through IStorageFile, same as every other load path
    private static async Task LoadArgFileAsync(string path)
    {
        var file = await Services.GetRequiredService<IStorageService>().TryGetFileFromPathAsync(path);
        if (file is null)
        {
            Services.GetRequiredService<INotificationService>().ShowError($"File not found: {path}");
            return;
        }

        await Services.GetRequiredService<MainViewModel>().LoadFileAsync(file);
    }

    // Single-view targets (e.g. browser/WASM) have no Window, so host MainView directly and wire the
    // TopLevel + notification manager once it attaches - the job MainWindow's ctor does on desktop.
    private static MainView CreateSingleView()
    {
        var mainView = Services.GetRequiredService<MainView>();
        mainView.AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(mainView) is not { } topLevel)
                return;

            Services.GetRequiredService<ITopLevelProvider>().SetTopLevel(topLevel);
            Services.GetRequiredService<INotificationService>().Setup(new WindowNotificationManager(topLevel) { FontSize = 20 });
        };
        return mainView;
    }

    private void DisableAvaloniaDataAnnotationValidation()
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
