using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Views;

using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Views;

/// <summary>The app's window. If it is closed while a figure is edited, the app first goes back to the figures, which asks about unsaved changes and
/// puts the figure back on the portal.</summary>
public sealed partial class MainWindow : AppWindow
{
    private readonly FigureEditingViewModel _editing;

    public MainWindow(MainViewModel viewModel, ISettingsService settings) : base(settings)
    {
        _editing = viewModel.Editing;
        DataContext = viewModel;
        InitializeComponent();
        RestorePlacement();

        // The user may have come from the file manager.
        Activated += (_, _) => _ = viewModel.Figures.RefreshAsync();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (_editing.IsOpen && e.CloseReason != WindowCloseReason.OSShutdown)
        {
            e.Cancel = true;
            _ = CloseAfterEditingAsync();
        }
        base.OnClosing(e);
    }

    private async Task CloseAfterEditingAsync()
    {
        if (await _editing.CloseAsync())
            Close();
    }
}
