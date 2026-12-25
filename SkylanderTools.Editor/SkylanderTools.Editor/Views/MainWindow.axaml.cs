using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Views;
using SkylanderTools.Editor.ViewModels;

namespace SkylanderTools.Editor.Views;

/// <summary>The editor's window. It asks before unsaved changes get lost.</summary>
public sealed partial class MainWindow : AppWindow
{
    private readonly FigureDocumentViewModel _document;
    private bool _isCloseConfirmed;

    public MainWindow(MainViewModel viewModel, ISettingsService settings) : base(settings)
    {
        _document = viewModel.Document;
        DataContext = viewModel;
        InitializeComponent();
        RestorePlacement();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (_document.HasChanges && !_isCloseConfirmed && e.CloseReason != WindowCloseReason.OSShutdown)
        {
            e.Cancel = true;
            _ = CloseAfterConfirmationAsync();
        }
        base.OnClosing(e);
    }

    private async Task CloseAfterConfirmationAsync()
    {
        if (!await _document.ConfirmCloseAsync())
            return;

        _isCloseConfirmed = true;
        Close();
    }
}
