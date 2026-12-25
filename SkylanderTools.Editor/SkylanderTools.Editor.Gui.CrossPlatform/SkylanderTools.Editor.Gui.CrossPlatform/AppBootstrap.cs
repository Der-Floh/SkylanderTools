using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Editor.Gui.Core;

namespace SkylanderTools.Editor.Gui.CrossPlatform;

/// <summary>Shared Avalonia bootstrap for the cross-platform heads (Desktop, Browser), hosting the
/// editor's <see cref="App"/> from SkylanderTools.Editor.Gui.Core.</summary>
public static class AppBootstrap
{
    /// <summary>Configures the Avalonia app builder shared by the cross-platform heads.</summary>
    /// <param name="configurePlatformServices">Registers the services that only the head's platform offers.</param>
    public static AppBuilder Configure(Action<IServiceCollection>? configurePlatformServices = null)
        => AppBuilder.Configure(() => new App(configurePlatformServices))
            .WithInterFont()
            .LogToTrace();
}
