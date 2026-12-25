using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Mvvm;

using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Views;

namespace VirtualSkylanderPortal;

/// <summary>The virtual portal's application.</summary>
/// <param name="configurePlatformServices">Registers the emulators and controllers that the current platform supports.</param>
public sealed partial class App(Action<IServiceCollection>? configurePlatformServices) : SkyApplication(configurePlatformServices)
{
    private static readonly TimeSpan PortalCheckInterval = TimeSpan.FromSeconds(2);

    /// <summary>Creates the application without platform services, e.g. for the designer.</summary>
    public App() : this(null) { }

    /// <inheritdoc/>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc/>
    protected override void ConfigureServices(IServiceCollection services) => services.AddVirtualPortalGuiCore();

    /// <inheritdoc/>
    protected override Window CreateMainWindow(IServiceProvider services)
        => new MainWindow { DataContext = services.GetRequiredService<MainViewModel>() };

    /// <inheritdoc/>
    protected override void OnStarted(IServiceProvider services, IReadOnlyList<string> args)
        => _ = FollowPortalAsync(services.GetRequiredService<SkylanderPortalViewModel>());

    // The emulator can be started, closed or used to change figures at any time.
    private static async Task FollowPortalAsync(SkylanderPortalViewModel portal)
    {
        while (true)
        {
            await portal.RefreshAsync();
            await Task.Delay(PortalCheckInterval);
        }
    }
}
