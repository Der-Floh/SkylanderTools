using Avalonia;

using SkylanderTools.Editor.Gui.Core;

namespace SkylanderTools.Editor.Gui.CrossPlatform;

/// <summary>Shared Avalonia bootstrap for the cross-platform heads (Desktop, Browser), hosting the
/// editor's <see cref="App"/> from SkylanderTools.Editor.Gui.Core.</summary>
public static class AppBootstrap
{
    /// <summary>Configures the Avalonia app builder shared by the cross-platform heads.</summary>
    public static AppBuilder Configure()
        => AppBuilder.Configure<App>()
            .WithInterFont()
            .LogToTrace();
}
