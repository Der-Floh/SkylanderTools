using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Editor.Extensions;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.FigureTransferServ;
using VirtualSkylanderPortal.Service.KeyPressServ;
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
        services.AddSingleton(new AppInfo { Name = "Virtual Skylander Portal", PackageName = App.PackageName, HasHats = true, HasController = true });

        services.AddEditorPages();
        services.AddSingleton<ISkyFileFactory, SkyFileFactory>();
        services.AddSingleton(VirtualFigureStoreOptions.Default);
        services.AddSingleton<IVirtualFigureStore, VirtualFigureStore>();
        services.AddSingleton<IVirtualPortalSelector, VirtualPortalSelector>();
        services.AddSingleton<IVirtualPortalService, VirtualPortalService>();
        services.AddSingleton<IFigureContentService, FigureContentService>();
        services.AddSingleton<IFigureService, FigureService>();
        services.AddSingleton<IFigureTransferService, FigureTransferService>();
        services.AddSingleton<IKeyPressService, KeyPressService>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<ISettingsSection, FigureFolderViewModel>();
        services.AddSingleton<FigureCopiesViewModel>();
        services.AddSingleton<SkylanderListsViewModel>();
        services.AddSingleton<SkylanderPortalViewModel>();
        services.AddSingleton<FigureEditingViewModel>();

        return services;
    }
}
