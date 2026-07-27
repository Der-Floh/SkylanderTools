using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

using VirtualSkylanderPortal.Gui.Core.ViewModels;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>The app's top-level window, hosting <see cref="MainView"/> and its notification manager.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Parameterless ctor for the XAML designer / runtime loader; the app constructs this via DI.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>Creates the window from its DI-provided view model and services.</summary>
    public MainWindow(MainViewModel viewModel, INotificationService notificationService, ITopLevelProvider topLevelProvider)
    {
        InitializeComponent();
        DataContext = viewModel;

        topLevelProvider.SetTopLevel(this);
        notificationService.Setup(MainWindowNotificationManager);
    }
}
