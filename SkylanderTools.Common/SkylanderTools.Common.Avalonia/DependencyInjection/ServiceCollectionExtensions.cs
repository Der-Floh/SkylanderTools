using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;
using SkylanderTools.Common.Avalonia.Utilities;

namespace SkylanderTools.Common.Avalonia.DependencyInjection;

/// <summary>Registers the cross-cutting services shared by every Avalonia app in the solution.</summary>
public static class ServiceCollectionExtensions
{
#if DEBUG
    private const LogLevel MinimumLogLevel = LogLevel.Debug;
#else
    private const LogLevel MinimumLogLevel = LogLevel.Warning;
#endif

    /// <summary>Registers logging plus the notification, storage, launcher and top-level services.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddCommonAvaloniaServices(this IServiceCollection services)
    {
        services.AddLogging(builder =>
        {
            // AddConsole() queues writes on a background Thread, which single-threaded WASM can't
            // start (throws PlatformNotSupportedException) - use a synchronous logger there instead.
            if (PlatformInfo.IsBrowser)
                builder.AddProvider(new SyncConsoleLoggerProvider());
            else
                builder.AddConsole();

            builder.SetMinimumLevel(MinimumLogLevel);
        });

        services.AddSingleton<ITopLevelProvider, TopLevelProvider>();
        services.AddSingleton<IStorageService, StorageService>();
        services.AddSingleton<ILauncherService, LauncherService>();
        services.AddSingleton<INotificationService, NotificationService>();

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
