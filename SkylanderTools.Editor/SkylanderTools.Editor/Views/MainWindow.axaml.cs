using System.ComponentModel;

using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Views;
using SkylanderTools.Editor.ViewModels;

namespace SkylanderTools.Editor.Views;

/// <summary>The editor's window. Its icon is the open figure, and it asks before unsaved changes get lost.</summary>
public sealed partial class MainWindow : AppWindow
{
    private readonly FigureDocumentViewModel _document;
    private readonly WindowIcon? _appIcon;
    private bool _isCloseConfirmed;

    public MainWindow(MainViewModel viewModel, ISettingsService settings) : base(settings)
    {
        _document = viewModel.Document;
        DataContext = viewModel;
        InitializeComponent();
        _appIcon = Icon;
        _document.PropertyChanged += OnDocumentChanged;
        ScalingChanged += (_, _) => _ = UpdateIconAsync();
        RestorePlacement();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (_document.HasUnsavedChanges && !_isCloseConfirmed && e.CloseReason != WindowCloseReason.OSShutdown)
        {
            e.Cancel = true;
            _ = CloseAfterConfirmationAsync();
        }
        base.OnClosing(e);
    }

    private void OnDocumentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FigureDocumentViewModel.Info))
            _ = UpdateIconAsync();
    }

    private async Task UpdateIconAsync()
    {
        var figure = _document.Info;
        var picture = figure is null ? null : await PictureCache.GetAsync(figure.Picture);
        if (figure == _document.Info)
            Icon = picture is null ? _appIcon : WindowIconFactory.Create(picture, RenderScaling);
    }

    private async Task CloseAfterConfirmationAsync()
    {
        if (!await _document.ConfirmCloseAsync())
            return;

        _isCloseConfirmed = true;
        Close();
    }
}
