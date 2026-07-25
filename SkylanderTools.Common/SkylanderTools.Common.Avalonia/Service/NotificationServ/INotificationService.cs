using Avalonia.Controls.Notifications;

namespace SkylanderTools.Common.Avalonia.Service.NotificationServ;

/// <summary>Shows toast notifications through the window's <see cref="WindowNotificationManager"/>,
/// queueing any raised before the manager is attached.</summary>
public interface INotificationService
{
    /// <summary>Attaches the manager that renders toasts, flushing any queued notifications.</summary>
    /// <param name="notificationManager">The window's notification manager.</param>
    void Setup(WindowNotificationManager notificationManager);

    /// <summary>Shows an information toast with a default title.</summary>
    void ShowInfo(string message);

    /// <summary>Shows an information toast with an explicit title.</summary>
    void ShowInfo(string title, string message);

    /// <summary>Shows a success toast with a default title.</summary>
    void ShowSuccess(string message);

    /// <summary>Shows a success toast with an explicit title.</summary>
    void ShowSuccess(string title, string message);

    /// <summary>Shows a warning toast with a default title.</summary>
    void ShowWarning(string message);

    /// <summary>Shows a warning toast with an explicit title.</summary>
    void ShowWarning(string title, string message);

    /// <summary>Shows an error toast with a default title.</summary>
    void ShowError(string message);

    /// <summary>Shows an error toast with an explicit title.</summary>
    void ShowError(string title, string message);

    /// <summary>Shows a toast with an explicit title, message, and severity.</summary>
    void ShowNotification(string title, string message, NotificationType type);

    /// <summary>Shows a fully-configured notification (supports click handlers and custom expiry).</summary>
    void ShowNotification(Notification notification);
}
