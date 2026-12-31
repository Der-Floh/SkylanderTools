using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Common.Avalonia.Repository.SettingsRepo;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.ClipboardServ;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.LifetimeServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Service.SetupServ;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;
using SkylanderTools.Common.Avalonia.ViewModels;

namespace SkylanderTools.Common.Avalonia.DependencyInjection;

/// <summary>Registers what both apps share.</summary>
public static class ServiceCollectionExtensions
{
#if DEBUG
    private const LogLevel MinimumLogLevel = LogLevel.Debug;
#else
    private const LogLevel MinimumLogLevel = LogLevel.Warning;
#endif

    /// <summary>Registers the shared services and view models. The app adds its <see cref="AppInfo"/>, and the platform can
    /// replace the storage, the setup, the file type and the update services.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddCommonAvaloniaServices(this IServiceCollection services)
    {
        services.AddLogging(builder =>
        {
            // AddConsole() queues writes on a background Thread, which single-threaded WASM can't
            // start (throws PlatformNotSupportedException) - use a synchronous logger there instead.
            if (OperatingSystem.IsBrowser())
                builder.AddProvider(new SyncConsoleLoggerProvider());
            else
                builder.AddConsole();

            builder.SetMinimumLevel(MinimumLogLevel);
        });

        services.AddSingleton<IAppDataStore>(provider => FileSystemAppDataStore.CreateFor(provider.GetRequiredService<AppInfo>().PackageName));
        services.AddSingleton<ISettingsRepository, SettingsRepository>();

        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IAppearanceService, AppearanceService>();
        services.AddSingleton<ITopLevelProvider, TopLevelProvider>();
        services.AddSingleton<IStorageService, StorageService>();
        services.AddSingleton<IClipboardService, ClipboardService>();
        services.AddSingleton<ILauncherService, LauncherService>();
        services.AddSingleton<IAppLifetimeService, AppLifetimeService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<ISkyAssetService, SkyAssetService>();
        services.AddSingleton<IUpdateService, NoUpdateService>();
        services.AddSingleton<IAppInstallation, StandaloneAppInstallation>();
        services.AddSingleton<IAppUpdater, AppUpdater>();
        services.AddSingleton<IAppSetup, NoAppSetup>();
        services.AddSingleton<IFileTypeService, NoFileTypeService>();
        services.AddSingleton<IFileIconService, NoFileIconService>();

        services.AddSingleton<UpdateViewModel>();
        services.AddSingleton<FileTypeViewModel>();
        services.AddSingleton<SetupViewModel>();
        services.AddSingleton<SettingsViewModel>();

        return services;
    }

    private sealed class SyncConsoleLoggerProvider : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new SyncConsoleLogger(categoryName);
        public void Dispose() { }
    }

    private sealed class SyncConsoleLogger(string categoryName) : ILogger
    {
        public bool IsEnabled(LogLevel logLevel) => true;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Console.WriteLine($"[{logLevel}] {categoryName}: {formatter(state, exception)}");
            if (exception is not null)
                Console.WriteLine(exception.ToString());
        }
    }
}
