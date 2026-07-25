namespace SkylanderTools.Common.Avalonia.DependencyInjection;

/// <summary>Holds the built service provider so XAML-instantiated types with no constructor injection
/// (e.g. <c>ViewLocator</c>) can resolve services. Each app sets this once, right after building its
/// container.</summary>
public static class AppServiceProvider
{
    private static IServiceProvider? _services;

    /// <summary>The built service provider. Throws if accessed before <see cref="Initialize"/>.</summary>
    public static IServiceProvider Services =>
        _services ?? throw new InvalidOperationException("AppServiceProvider has not been initialized.");

    /// <summary>Sets the service provider once, right after the app builds its container.</summary>
    /// <param name="services">The application's built service provider.</param>
    public static void Initialize(IServiceProvider services)
    {
        if (_services is not null)
            throw new InvalidOperationException("AppServiceProvider is already initialized.");

        _services = services ?? throw new ArgumentNullException(nameof(services));
    }
}
