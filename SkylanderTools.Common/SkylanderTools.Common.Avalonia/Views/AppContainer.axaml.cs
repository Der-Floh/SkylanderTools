using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Views;

/// <summary>Holds the content of an app, in its window as well as in the browser: scales it to the chosen interface size and
/// shows notifications and questions on top.</summary>
public sealed partial class AppContainer : UserControl
{
    private const string CaptionSpaceKey = "CaptionSpace";
    private const string WebClass = "web";

    private readonly IAppearanceService _appearance;
    private readonly INotificationService _notifications;
    private readonly ITopLevelProvider _topLevelProvider;

    static AppContainer() => WheelScrolling.Enable();

    public AppContainer(Control content, IAppearanceService appearance, INotificationService notifications, IDialogService dialogs, ITopLevelProvider topLevelProvider)
    {
        InitializeComponent();
        _appearance = appearance;
        _notifications = notifications;
        _topLevelProvider = topLevelProvider;
        MainContent.Content = content;
        DialogArea.DataContext = dialogs;
        Classes.Set(WebClass, OperatingSystem.IsBrowser());
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevelProvider.SetTopLevel(TopLevel.GetTopLevel(this)!);
        _notifications.Setup(NotificationArea);
        _appearance.ScaleChanged += OnScaleChanged;
        ApplyScale();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _appearance.ScaleChanged -= OnScaleChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnScaleChanged(object? sender, EventArgs e) => ApplyScale();

    private void ApplyScale()
    {
        Scaler.LayoutTransform = new ScaleTransform(_appearance.Scale, _appearance.Scale);

        // The window draws its buttons at their own size, so the room that the app bar leaves for them must not grow along.
        if (this.TryFindResource(CaptionSpaceKey, out var space) && space is double width)
            MainContent.Resources[CaptionSpaceKey] = width / _appearance.Scale;
    }
}
