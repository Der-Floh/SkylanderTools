using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Data;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>The editor's main view model: the open figure with its pages, and the title of the app.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly AppInfo _app;

    public MainViewModel(AppInfo app, EditorPagesViewModel pages)
    {
        _app = app;
        Pages = pages;
        Document.PropertyChanged += OnDocumentChanged;
    }

    public string AppName => _app.Name;

    /// <summary>The title of the window.</summary>
    public string Title => Document.Info is { } info ? $"{AppName} - {info.Name}" : AppName;

    public EditorPagesViewModel Pages { get; }

    /// <summary>The open figure.</summary>
    public FigureDocumentViewModel Document => Pages.Document;

    private void OnDocumentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FigureDocumentViewModel.Info))
            OnPropertyChanged(nameof(Title));
    }
}
