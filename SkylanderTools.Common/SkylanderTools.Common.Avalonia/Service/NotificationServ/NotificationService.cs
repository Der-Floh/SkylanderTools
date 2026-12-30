using Avalonia.Controls.Notifications;
using Avalonia.Interactivity;
using Avalonia.Threading;

using Microsoft.Extensions.Logging;

namespace SkylanderTools.Common.Avalonia.Service.NotificationServ;

/// <inheritdoc cref="INotificationService"/>
public sealed class NotificationService(ILogger<NotificationService> logger) : INotificationService
{
    private const string ClickableClass = "clickable";

    private static readonly TimeSpan ReadingTime = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ReadingTimeWithClick = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan UntilClosed = TimeSpan.Zero;

    private readonly Queue<Action<WindowNotificationManager>> _waiting = new();
    private WindowNotificationManager? _manager;

    public void Setup(WindowNotificationManager notificationManager)
    {
        ArgumentNullException.ThrowIfNull(notificationManager);
        if (notificationManager.IsLoaded)
            Use(notificationManager);
        else
            notificationManager.Loaded += OnManagerLoaded;
    }

    public void ShowSuccess(string message, string title = "Success", Action? onClick = null)
        => ShowMessage(NotificationType.Success, title, message, onClick);

    public void ShowWarning(string message, string title = "Warning", Action? onClick = null)
        => ShowMessage(NotificationType.Warning, title, message, onClick);

    public void ShowError(string message, string title = "Error") => ShowMessage(NotificationType.Error, title, message, onClick: null);

    public void ShowNotice(object notice, NotificationType type, Action? onClosed = null)
    {
        ArgumentNullException.ThrowIfNull(notice);
        logger.LogDebug("Notice: {Notice}", notice.GetType().Name);
        Show(manager => manager.Show(notice, type, UntilClosed, onClick: null, onClosed));
    }

    private void ShowMessage(NotificationType type, string title, string message, Action? onClick)
    {
        logger.LogDebug("Notification: type={Type}, title={Title}, message={Message}", type, title, message);
        var expiration = onClick is null ? ReadingTime : ReadingTimeWithClick;
        string[] classes = onClick is null ? [] : [ClickableClass];
        Show(manager => manager.Show(new Notification(title, message, type), type, expiration, onClick, onClose: null, classes));
    }

    private void Show(Action<WindowNotificationManager> show)
    {
        // Posting instead of waiting keeps background threads from blocking on a busy window.
        if (!Dispatcher.UIThread.CheckAccess())
            Dispatcher.UIThread.Post(() => Show(show));
        else if (_manager is null)
            _waiting.Enqueue(show);
        else
            show(_manager);
    }

    private void OnManagerLoaded(object? sender, RoutedEventArgs e)
    {
        var manager = (WindowNotificationManager)sender!;
        manager.Loaded -= OnManagerLoaded;
        Use(manager);
    }

    private void Use(WindowNotificationManager manager)
    {
        _manager = manager;
        while (_waiting.TryDequeue(out var show))
            show(manager);
    }
}
