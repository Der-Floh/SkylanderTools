using Avalonia.Controls.Notifications;
using Avalonia.Interactivity;
using Avalonia.Threading;

using Microsoft.Extensions.Logging;

namespace SkylanderTools.Common.Avalonia.Service.NotificationServ;

/// <inheritdoc cref="INotificationService"/>
public sealed class NotificationService : INotificationService
{
    private WindowNotificationManager? _manager;
    private bool _managerReady;
    private readonly ILogger<NotificationService> _logger;
    private readonly Queue<Notification> _pendingNotifications = new();

    /// <summary>Creates the service with the logger used for notification diagnostics.</summary>
    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc/>
    public void Setup(WindowNotificationManager notificationManager)
    {
        _manager = notificationManager;
        notificationManager.Loaded += OnManagerLoaded;
    }

    private void OnManagerLoaded(object? sender, RoutedEventArgs e)
    {
        _manager!.Loaded -= OnManagerLoaded;
        _managerReady = true;

        while (_pendingNotifications.Count != 0)
        {
            ShowNotification(_pendingNotifications.Dequeue());
        }
    }

    /// <inheritdoc/>
    public void ShowInfo(string message) => ShowInfo("Information", message);
    /// <inheritdoc/>
    public void ShowInfo(string title, string message) => ShowNotification(title, message, NotificationType.Information);

    /// <inheritdoc/>
    public void ShowSuccess(string message) => ShowSuccess("Success", message);
    /// <inheritdoc/>
    public void ShowSuccess(string title, string message) => ShowNotification(title, message, NotificationType.Success);

    /// <inheritdoc/>
    public void ShowWarning(string message) => ShowWarning("Warning", message);
    /// <inheritdoc/>
    public void ShowWarning(string title, string message) => ShowNotification(title, message, NotificationType.Warning);

    /// <inheritdoc/>
    public void ShowError(string message) => ShowError("Error", message);
    /// <inheritdoc/>
    public void ShowError(string title, string message) => ShowNotification(title, message, NotificationType.Error);

    /// <inheritdoc/>
    public void ShowNotification(string title, string message, NotificationType type)
        => ShowNotification(new Notification { Type = type, Title = title, Message = message });

    /// <inheritdoc/>
    public void ShowNotification(Notification notification)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Invoke(() => ShowNotification(notification));
            return;
        }

        if (!_managerReady || _manager is null)
        {
            _pendingNotifications.Enqueue(notification);
            return;
        }

        string[] classes = notification.OnClick is null ? [] : ["clickable"];
        // Give clickable notifications extra dwell time, but only when a finite expiry is already set -
        // extending TimeSpan.Zero would turn a manager-default/persistent toast into a 5s one.
        if (classes.Length != 0 && notification.Expiration != TimeSpan.Zero)
            notification.Expiration += TimeSpan.FromSeconds(5);

        _logger.LogDebug("Showing notification: type={Type}, title={Title}", notification.Type, notification.Title);
        _manager.Show(notification, notification.Type, notification.Expiration, notification.OnClick, notification.OnClose, classes);
    }
}
