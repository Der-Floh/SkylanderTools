using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;
using VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;
using VirtualSkylanderPortal.Gui.Core.Service.PortalServ;
using VirtualSkylanderPortal.Gui.Core.ViewModels;

namespace VirtualSkylanderPortal.Gui.Core;

/// <summary>Registers the services and view models of the virtual portal.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers everything that works on every platform. The emulators (<see cref="IVirtualPortal"/>)
    /// and controllers are added by the heads.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddVirtualPortalGuiCore(this IServiceCollection services)
    {
        services.AddSingleton<ISkylanderRepository, SkylanderRepository>();
        services.AddSingleton<ISkyFileFactory, SkyFileFactory>();
        services.AddSingleton<ISkyFileSerializer, SkyFileSerializer>();
        services.AddSingleton<ISkyAssetService, SkyAssetService>();
        services.AddSingleton(VirtualFigureStoreOptions.Default);
        services.AddSingleton<IVirtualFigureStore, VirtualFigureStore>();
        services.AddSingleton<IVirtualPortalSelector, VirtualPortalSelector>();
        services.AddSingleton<IVirtualPortalService, VirtualPortalService>();
        services.AddSingleton<IFigureService, FigureService>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<SkylanderListViewModel>();
        services.AddSingleton<SkylanderPortalViewModel>();

        return services;
    }
}
