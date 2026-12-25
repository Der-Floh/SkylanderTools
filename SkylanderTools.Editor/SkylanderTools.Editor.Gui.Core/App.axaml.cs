using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Editor.Gui.Core.ViewModels;
using SkylanderTools.Editor.Gui.Core.Views;

namespace SkylanderTools.Editor.Gui.Core;

/// <summary>The editor's application.</summary>
/// <param name="configurePlatformServices">Registers the USB drivers of the current platform.</param>
public sealed partial class App(Action<IServiceCollection>? configurePlatformServices) : SkyApplication(configurePlatformServices)
{
    /// <summary>Creates the application without platform services, e.g. for the browser and the designer.</summary>
    public App() : this(null) { }

    /// <inheritdoc/>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc/>
    protected override void ConfigureServices(IServiceCollection services) => services.AddEditorGuiCore();

    /// <inheritdoc/>
    protected override Window CreateMainWindow(IServiceProvider services)
        => new MainWindow { DataContext = services.GetRequiredService<MainViewModel>() };

    /// <inheritdoc/>
    protected override Control CreateMainView(IServiceProvider services)
        => new MainView { DataContext = services.GetRequiredService<MainViewModel>() };

    /// <inheritdoc/>
    protected override void OnStarted(IServiceProvider services, IReadOnlyList<string> args)
    {
        if (args.Count > 0)
            _ = services.GetRequiredService<MainViewModel>().OpenAsync(args[0]);
    }
}
