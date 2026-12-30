using Avalonia.Controls.Notifications;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Collects the notifications instead of showing them.</summary>
public sealed class FakeNotificationService : INotificationService
{
    private Action? _onNoticeClosed;

    public List<string> Messages { get; } = [];

    public List<object> Notices { get; } = [];

    public void Setup(WindowNotificationManager notificationManager) { }

    public void ShowSuccess(string message, string title = "Success", Action? onClick = null) => Messages.Add($"{title}: {message}");

    public void ShowWarning(string message, string title = "Warning", Action? onClick = null) => Messages.Add($"{title}: {message}");

    public void ShowError(string message, string title = "Error") => Messages.Add($"{title}: {message}");

    public void ShowNotice(object notice, NotificationType type, Action? onClosed = null)
    {
        Notices.Add(notice);
        _onNoticeClosed = onClosed;
    }

    /// <summary>Does what happens when the user closes the last notice.</summary>
    public void CloseNotice() => _onNoticeClosed?.Invoke();
}
