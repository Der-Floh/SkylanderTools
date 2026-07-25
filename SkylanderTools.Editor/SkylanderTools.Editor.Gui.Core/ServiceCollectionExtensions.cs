using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;

using SkylanderTools.Editor.Gui.Core.Service.GithubServ;
using SkylanderTools.Editor.Gui.Core.ViewModels;
using SkylanderTools.Editor.Gui.Core.Views;

namespace SkylanderTools.Editor.Gui.Core;

/// <summary>Registers every platform-agnostic editor service, view, and view model. Platform-specific
/// USB transports are added per shell via <see cref="App.ConfigureShellServices"/>.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers the editor's services, views, and view models into <paramref name="services"/>.</summary>
    public static IServiceCollection AddEditorGuiCore(this IServiceCollection services)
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
        services.AddSingleton<IGithubService, GithubService>();
        services.AddSingleton<IPortalConnectionService, PortalConnectionService>();

        // views
        services.AddTransient<MainWindow>();
        services.AddTransient<MainView>();

        // view models
        services.AddSingleton<MainViewModel>();

        return services;
    }
}
