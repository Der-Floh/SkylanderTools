using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;
using SkylanderTools.Common.Portal;

namespace SkylanderTools.Editor.Gui.Core.Views;

/// <summary>The editor's top-level window, hosting <see cref="MainView"/> and wiring the notification
/// manager and portal lifecycle.</summary>
public sealed partial class MainWindow : Window
{
    private readonly INotificationService _notificationService;
    private readonly ITopLevelProvider _topLevelProvider;

    /// <summary>Design-time constructor - real usage always goes through DI.</summary>
    public MainWindow() : this(new MainView(), null!, null!, null!) { }

    /// <summary>Creates the window from its DI-provided view and services.</summary>
    public MainWindow(MainView mainView, INotificationService notificationService, ITopLevelProvider topLevelProvider, IPortalConnectionService portalService)
    {
        _notificationService = notificationService;
        _topLevelProvider = topLevelProvider;

        InitializeComponent();
        ResponsiveHost.Children.Insert(0, mainView);
        DataContext = mainView.DataContext;

        // The parameterless design-time ctor passes null services; skip the DI wiring there.
        if (Design.IsDesignMode)
            return;

        Closing += (_, _) => portalService.Dispose();

        _topLevelProvider.SetTopLevel(this);
        _notificationService.Setup(MainWindowNotificationManager);
    }
}