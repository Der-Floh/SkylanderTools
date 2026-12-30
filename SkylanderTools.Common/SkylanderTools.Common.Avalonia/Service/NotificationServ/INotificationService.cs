using Avalonia.Controls.Notifications;

namespace SkylanderTools.Common.Avalonia.Service.NotificationServ;

/// <summary>Shows short messages in a corner of the app. Can be called from any thread and before the window is ready, in
/// which case the messages follow as soon as possible.</summary>
public interface INotificationService
{
    void Setup(WindowNotificationManager notificationManager);

    /// <param name="message">The text of the message.</param>
    /// <param name="title">The title of the message.</param>
    /// <param name="onClick">Runs when the user clicks the message.</param>
    void ShowSuccess(string message, string title = "Success", Action? onClick = null);

    /// <param name="message">The text of the message.</param>
    /// <param name="title">The title of the message.</param>
    /// <param name="onClick">Runs when the user clicks the message.</param>
    void ShowWarning(string message, string title = "Warning", Action? onClick = null);

    /// <param name="message">The text of the message.</param>
    /// <param name="title">The title of the message.</param>
    void ShowError(string message, string title = "Error");

    /// <summary>Shows a view model with buttons of its own, which stays until the user closes it.</summary>
    /// <param name="notice">The view model.</param>
    /// <param name="type">What kind of notice it is.</param>
    /// <param name="onClosed">Runs when the user has closed the notice.</param>
    void ShowNotice(object notice, NotificationType type, Action? onClosed = null);
}
