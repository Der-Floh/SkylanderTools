using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;
using VirtualSkylanderPortal.Gui.Core.Service.PortalServ;
using VirtualSkylanderPortal.Gui.Core.ViewModels;
using VirtualSkylanderPortal.Gui.Core.Views;

namespace VirtualSkylanderPortal.Gui.Core;

/// <summary>Registers every platform-agnostic virtual-portal service, view, and view model. The
/// concrete <c>IVirtualPortal</c> backends (e.g. RPCS3) are added per shell via
/// <see cref="App.ConfigureShellServices"/>.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers the virtual portal's services, views, and view models into <paramref name="services"/>.</summary>
    public static IServiceCollection AddVirtualPortalGuiCore(this IServiceCollection services)
    {
#if DEBUG
        var minLevel = LogLevel.Debug;
#else
        var minLevel = LogLevel.Warning;
#endif
        services.AddCommonAvaloniaServices(minLevel);

        // services
        services.AddSingleton<ISkylanderRepository, SkylanderRepository>();
        services.AddSingleton<ISkyFileFactory, SkyFileFactory>();
        services.AddSingleton<ISkyFileSerializer, SkyFileSerializer>();
        services.AddSingleton<IVirtualFigureStore, VirtualFigureStore>();
        services.AddSingleton<IVirtualPortalService, VirtualPortalService>();

        // views
        services.AddTransient<MainWindow>();

        // view models
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<SkylanderListViewModel>();
        services.AddSingleton<SkylanderPortalViewModel>();

        return services;
    }
}
