using Avalonia.Controls.Notifications;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

internal sealed class FakeNotificationService : INotificationService
{
    public List<string> Messages { get; } = [];

    public void Setup(WindowNotificationManager notificationManager) { }

    public void ShowSuccess(string message, string title = "Success", Action? onClick = null) => Messages.Add($"{title}: {message}");

    public void ShowWarning(string message, string title = "Warning", Action? onClick = null) => Messages.Add($"{title}: {message}");

    public void ShowError(string message, string title = "Error") => Messages.Add($"{title}: {message}");
}
