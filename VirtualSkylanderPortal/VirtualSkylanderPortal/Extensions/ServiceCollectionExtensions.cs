using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Extensions;

/// <summary>Registers the services and view models of the virtual portal.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers everything that works on every platform. The heads add the pictures, the emulators
    /// (<see cref="IVirtualPortal"/>), controllers, the focus of windows and updates.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddVirtualPortalServices(this IServiceCollection services)
    {
        services.AddSingleton(new AppInfo { Name = "Virtual Skylander Portal", PackageName = App.PackageName, HasController = true });

        services.AddSingleton<ISkylanderRepository, SkylanderRepository>();
        services.AddSingleton<ISkyFileFactory, SkyFileFactory>();
        services.AddSingleton<ISkyFileSerializer, SkyFileSerializer>();
        services.AddSingleton(VirtualFigureStoreOptions.Default);
        services.AddSingleton<IVirtualFigureStore, VirtualFigureStore>();
        services.AddSingleton<IVirtualPortalSelector, VirtualPortalSelector>();
        services.AddSingleton<IVirtualPortalService, VirtualPortalService>();
        services.AddSingleton<IFigureContentService, FigureContentService>();
        services.AddSingleton<IFigureService, FigureService>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<SkylanderListsViewModel>();
        services.AddSingleton<SkylanderPortalViewModel>();

        return services;
    }
}
