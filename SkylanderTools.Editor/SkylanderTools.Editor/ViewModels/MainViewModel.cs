using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;
using SkylanderTools.Editor.ViewModels.Pages;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>The editor's main view model: shows the open figure and the page the user chose.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly AppInfo _app;
    private readonly IAppearanceService _appearance;
    private readonly StartPageViewModel _startPage;
    private readonly WaitingPageViewModel _waitingPage;
    private readonly ReadOnlyFigurePageViewModel _readOnlyPage = new();
    private FigureEditorViewModel? _editor;

    public MainViewModel(AppInfo app, FigureDocumentViewModel document, NavigationViewModel navigation, SettingsViewModel settings, IAppearanceService appearance)
    {
        _app = app;
        _appearance = appearance;
        _startPage = new(document);
        _waitingPage = new(document);
        Document = document;
        Navigation = navigation;
        Settings = settings;

        document.Opened += ShowFigurePage;
        document.PropertyChanged += OnDocumentChanged;
        navigation.PropertyChanged += OnNavigationChanged;
        appearance.HatDesignChanged += (_, _) => RefreshPictures();
    }

    public string AppName => _app.Name;

    /// <summary>The open figure.</summary>
    public FigureDocumentViewModel Document { get; }

    public NavigationViewModel Navigation { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>The title of the window.</summary>
    public string Title => Document.Info is { } info ? $"{AppName} - {info.Name}" : AppName;

    /// <summary>The view model of the page that is shown.</summary>
    public object CurrentPage
    {
        get
        {
            if (Navigation.Page == EditorPage.Settings)
                return Settings;
            if (!Document.HasFigure)
                return Document.IsPortalMode ? _waitingPage : _startPage;
            return Document.Editor?.GetPage(Navigation.Page) ?? (object)_readOnlyPage;
        }
    }

    /// <summary>Whether the panel that describes the open figure is shown.</summary>
    public bool IsFigurePanelVisible => Document.HasFigure && Navigation.Page != EditorPage.Settings;

    /// <summary>Whether the choice between several open figures is shown.</summary>
    public bool IsFigurePickerVisible => Document.HasSeveralFigures && Navigation.Page != EditorPage.Settings;

    private void ShowFigurePage() => Navigation.GoTo(EditorPage.Figure);

    private void OnDocumentChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(FigureDocumentViewModel.Editor):
                WatchEditor(Document.Editor);
                Navigation.Update(Document.Info, Document.Editor);
                UpdatePage();
                break;
            case nameof(FigureDocumentViewModel.Info):
                _appearance.SetElement(Document.Info?.Element);
                Navigation.Update(Document.Info, Document.Editor);
                OnPropertyChanged(nameof(Title));
                break;
            case nameof(FigureDocumentViewModel.HasFigure) or nameof(FigureDocumentViewModel.HasSeveralFigures):
                UpdatePage();
                break;
            case nameof(FigureDocumentViewModel.IsPortalMode):
                if (Document.IsPortalMode)
                    ShowFigurePage();
                UpdatePage();
                break;
        }
    }

    private void OnNavigationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NavigationViewModel.Page))
            UpdatePage();
    }

    private void WatchEditor(FigureEditorViewModel? editor)
    {
        if (_editor is not null)
            _editor.PageRequested -= Navigation.GoTo;
        _editor = editor;
        if (editor is not null)
            editor.PageRequested += Navigation.GoTo;
    }

    private void UpdatePage()
    {
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(IsFigurePanelVisible));
        OnPropertyChanged(nameof(IsFigurePickerVisible));
    }

    private void RefreshPictures()
    {
        foreach (var figure in Document.Figures)
            figure.Editor?.RefreshPictures();
    }
}
