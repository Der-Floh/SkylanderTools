using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;
using SkylanderTools.Common.Avalonia.Utilities;

namespace SkylanderTools.Common.Avalonia.DependencyInjection;

/// <summary>Registers the cross-cutting Avalonia infrastructure (logging + notification/storage/top-level
/// services) shared by every Avalonia app in the solution.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers logging plus the notification, storage, and top-level services shared by
    /// every Avalonia app.</summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="minLevel">The minimum log level for the console logger.</param>
    public static IServiceCollection AddCommonAvaloniaServices(this IServiceCollection services, LogLevel minLevel)
    {
        services.AddLogging(builder =>
        {
            // AddConsole() queues writes on a background Thread, which single-threaded WASM can't
            // start (throws PlatformNotSupportedException) - use a synchronous logger there instead.
            if (PlatformInfo.IsBrowser)
                builder.AddProvider(new SyncConsoleLoggerProvider());
            else
                builder.AddConsole();

            builder.SetMinimumLevel(minLevel);
        });

        services.AddSingleton<ITopLevelProvider, TopLevelProvider>();
        services.AddSingleton<IStorageService, StorageService>();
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
