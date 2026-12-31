using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Views;

using VirtualSkylanderPortal.Extensions;
using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Views;

namespace VirtualSkylanderPortal;

/// <summary>The virtual portal's application.</summary>
/// <param name="configurePlatformServices">Registers the emulators and controllers that the current platform supports.</param>
public sealed partial class App(Action<IServiceCollection>? configurePlatformServices) : SkyApplication(configurePlatformServices)
{
    public const string PackageName = "VirtualSkylanderPortal";

    private static readonly TimeSpan PortalCheckInterval = TimeSpan.FromSeconds(2);

    /// <summary>Creates the application without platform services, for the designer.</summary>
    public App() : this(null) { }

    /// <inheritdoc/>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc/>
    protected override void ConfigureServices(IServiceCollection services) => services.AddVirtualPortalServices();

    /// <inheritdoc/>
    protected override Control CreateContent(IServiceProvider services)
        => new MainView { DataContext = services.GetRequiredService<MainViewModel>() };

    /// <inheritdoc/>
    protected override AppWindow CreateWindow(IServiceProvider services) => ActivatorUtilities.CreateInstance<MainWindow>(services);

    /// <inheritdoc/>
    protected override void OnStarted(IServiceProvider services, IReadOnlyList<string> args)
    {
        _ = services.GetRequiredService<SkylanderListsViewModel>().RefreshAsync();
        _ = FollowPortalAsync(services.GetRequiredService<SkylanderPortalViewModel>());
    }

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
