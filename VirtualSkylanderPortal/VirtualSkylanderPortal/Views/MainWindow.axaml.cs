using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Views;

using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Views;

/// <summary>The app's window.</summary>
public sealed partial class MainWindow : AppWindow
{
    public MainWindow(MainViewModel viewModel, ISettingsService settings) : base(settings)
    {
        DataContext = viewModel;
        InitializeComponent();
        RestorePlacement();
    }
}
