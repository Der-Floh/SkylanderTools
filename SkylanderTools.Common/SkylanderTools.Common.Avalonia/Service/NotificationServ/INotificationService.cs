using Avalonia.Controls.Notifications;

namespace SkylanderTools.Common.Avalonia.Service.NotificationServ;

/// <summary>Shows toast notifications. Can be called from any thread and before the window is ready, in
/// which case the notifications follow as soon as possible.</summary>
public interface INotificationService
{
    /// <summary>Attaches the manager that renders the toasts.</summary>
    /// <param name="notificationManager">The window's notification manager.</param>
    void Setup(WindowNotificationManager notificationManager);

    /// <summary>Shows a success toast.</summary>
    /// <param name="message">The text of the toast.</param>
    /// <param name="title">The title of the toast.</param>
    /// <param name="onClick">Runs when the user clicks the toast.</param>
    void ShowSuccess(string message, string title = "Success", Action? onClick = null);

    /// <summary>Shows a warning toast.</summary>
    /// <param name="message">The text of the toast.</param>
    /// <param name="title">The title of the toast.</param>
    /// <param name="onClick">Runs when the user clicks the toast.</param>
    void ShowWarning(string message, string title = "Warning", Action? onClick = null);

    /// <summary>Shows an error toast.</summary>
    /// <param name="message">The text of the toast.</param>
    /// <param name="title">The title of the toast.</param>
    void ShowError(string message, string title = "Error");
}
