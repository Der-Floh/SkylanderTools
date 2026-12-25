using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;
using SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;
using SkylanderTools.Editor.Gui.Core.Service.GithubServ;
using SkylanderTools.Editor.Gui.Core.ViewModels;
using SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

namespace SkylanderTools.Editor.Gui.Core;

/// <summary>Registers the services and view models of the editor.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers everything that works on every platform. USB drivers are added by the heads.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddEditorGuiCore(this IServiceCollection services)
    {
        services.AddSingleton<ISkylanderRepository, SkylanderRepository>();
        services.AddSingleton<ISkyFileSerializer, SkyFileSerializer>();
        services.AddSingleton<ISkyAssetService, SkyAssetService>();
        services.AddSingleton<IPortalConnectionService, PortalConnectionService>();
        services.AddSingleton<IFigureCatalogService, FigureCatalogService>();
        services.AddSingleton<IFigureFileService, FigureFileService>();
        services.AddSingleton<IGithubService, GithubService>();

        services.AddSingleton<IFigureEditorFactory, FigureEditorFactory>();
        services.AddSingleton<MainViewModel>();

        return services;
    }
}
