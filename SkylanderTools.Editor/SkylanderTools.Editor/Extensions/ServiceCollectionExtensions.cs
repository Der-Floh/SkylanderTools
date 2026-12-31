using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.Service.FigureFileServ;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;

namespace SkylanderTools.Editor.Extensions;

/// <summary>Registers the services and view models of the editor.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers everything that works on every platform. The heads add the pictures, USB drivers and updates.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddEditorServices(this IServiceCollection services)
    {
        services.AddSingleton(new AppInfo { Name = "SkylanderTools Editor", PackageName = App.PackageName, OpensFiles = true, HasElementColors = true, HasHats = true });
        services.AddSingleton<MainViewModel>();

        return services.AddEditorPages();
    }

    /// <summary>Registers what it takes to edit figures, which other apps can have as well.</summary>
    /// <param name="services">The service collection to add to.</param>
    public static IServiceCollection AddEditorPages(this IServiceCollection services)
    {
        services.AddSingleton<ISkylanderRepository, SkylanderRepository>();
        services.AddSingleton<ISkyFileSerializer, SkyFileSerializer>();
        services.AddSingleton<IPortalConnectionService, PortalConnectionService>();
        services.AddSingleton<IFigureCatalogService, FigureCatalogService>();
        services.AddSingleton<IFigureFileService, FigureFileService>();

        services.AddSingleton<IFigureEditorFactory, FigureEditorFactory>();
        services.AddSingleton<AdvancedModeViewModel>();
        services.AddSingleton<NavigationViewModel>();
        services.AddSingleton<FigureDocumentViewModel>();
        services.AddSingleton<EditorPagesViewModel>();

        return services;
    }
}
