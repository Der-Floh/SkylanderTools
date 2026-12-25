using Avalonia.Controls.Notifications;
using Avalonia.Interactivity;
using Avalonia.Threading;

using Microsoft.Extensions.Logging;

namespace SkylanderTools.Common.Avalonia.Service.NotificationServ;

/// <inheritdoc cref="INotificationService"/>
/// <summary>Creates the service with the logger used for notification diagnostics.</summary>
/// <param name="logger">The logger that records every notification.</param>
public sealed class NotificationService(ILogger<NotificationService> logger) : INotificationService
{
    private const string ClickableClass = "clickable";
    private static readonly TimeSpan ExtraTimeToClick = TimeSpan.FromSeconds(5);

    private readonly Queue<Notification> _pendingNotifications = new();
    private WindowNotificationManager? _manager;

    /// <inheritdoc/>
    public void Setup(WindowNotificationManager notificationManager)
        => notificationManager.Loaded += OnManagerLoaded;

    /// <inheritdoc/>
    public void ShowSuccess(string message, string title = "Success", Action? onClick = null)
        => Show(NotificationType.Success, title, message, onClick);

    /// <inheritdoc/>
    public void ShowWarning(string message, string title = "Warning", Action? onClick = null)
        => Show(NotificationType.Warning, title, message, onClick);

    /// <inheritdoc/>
    public void ShowError(string message, string title = "Error")
        => Show(NotificationType.Error, title, message, onClick: null);

    private void OnManagerLoaded(object? sender, RoutedEventArgs e)
    {
        _manager = (WindowNotificationManager)sender!;
        _manager.Loaded -= OnManagerLoaded;

        while (_pendingNotifications.Count != 0)
            Show(_pendingNotifications.Dequeue());
    }

    private void Show(NotificationType type, string title, string message, Action? onClick)
    {
        logger.LogDebug("Notification: type={Type}, title={Title}, message={Message}", type, title, message);
        var notification = new Notification(title, message, type, onClick: onClick);

        // Posting instead of waiting keeps background threads from blocking on a busy window.
        if (Dispatcher.UIThread.CheckAccess())
            Show(notification);
        else
            Dispatcher.UIThread.Post(() => Show(notification));
    }

    private void Show(Notification notification)
    {
        if (_manager is null)
        {
            _pendingNotifications.Enqueue(notification);
            return;
        }

        var isClickable = notification.OnClick is not null;
        var expiration = notification.Expiration + (isClickable ? ExtraTimeToClick : TimeSpan.Zero);
        _manager.Show(notification, notification.Type, expiration, notification.OnClick, notification.OnClose,
            isClickable ? [ClickableClass] : null);
    }
}
