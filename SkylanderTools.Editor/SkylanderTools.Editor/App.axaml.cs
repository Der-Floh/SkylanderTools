using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Views;
using SkylanderTools.Editor.Extensions;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.Views;

namespace SkylanderTools.Editor;

/// <summary>The editor's application.</summary>
/// <param name="configurePlatformServices">Registers the services that only the current platform offers.</param>
public sealed partial class App(Action<IServiceCollection>? configurePlatformServices) : SkyApplication(configurePlatformServices)
{
    public const string PackageName = "SkylanderTools.Editor";

    /// <summary>Creates the application without platform services, for the designer.</summary>
    public App() : this(null) { }

    /// <summary>Whether closing the app would lose changes of an open figure.</summary>
    public bool HasUnsavedChanges => Services?.GetRequiredService<FigureDocumentViewModel>().HasUnsavedChanges == true;

    /// <inheritdoc/>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc/>
    protected override void ConfigureServices(IServiceCollection services) => services.AddEditorServices();

    /// <inheritdoc/>
    protected override Control CreateContent(IServiceProvider services)
        => new MainView { DataContext = services.GetRequiredService<MainViewModel>() };

    /// <inheritdoc/>
    protected override AppWindow CreateWindow(IServiceProvider services) => ActivatorUtilities.CreateInstance<MainWindow>(services);

    /// <inheritdoc/>
    protected override void OnStarted(IServiceProvider services, IReadOnlyList<string> args)
    {
        if (args.Count > 0)
            _ = services.GetRequiredService<FigureDocumentViewModel>().OpenAsync(args);
    }
}
