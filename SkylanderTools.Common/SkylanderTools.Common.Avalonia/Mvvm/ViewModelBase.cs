using CommunityToolkit.Mvvm.ComponentModel;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Utilities;

namespace SkylanderTools.Common.Avalonia.Mvvm;

/// <summary>Base class for view models that run fallible work: failures are logged and shown to the user
/// instead of being lost.</summary>
/// <param name="notificationService">The service used to tell the user about failures.</param>
/// <param name="logger">The logger that receives the details of failures.</param>
public abstract class ViewModelBase(INotificationService notificationService, ILogger logger) : ObservableObject
{
    /// <summary>The service used to tell the user about results and failures.</summary>
    protected INotificationService Notifications { get; } = notificationService;

    /// <summary>Runs <paramref name="action"/> and reports its failure, if any.</summary>
    /// <param name="action">The work to run.</param>
    /// <param name="browserFireAndForget">Set this for any command whose <paramref name="action"/> can open a
    /// file/folder picker. Non-Chromium browsers never resolve the picker's task when the user cancels it,
    /// which would otherwise leave the owning command stuck "running" forever.</param>
    protected Task RunGuardedAsync(Func<Task> action, bool browserFireAndForget = false)
    {
        var task = ExecuteGuardedAsync(action);
        return browserFireAndForget && PlatformInfo.IsBrowser
            ? Task.CompletedTask
            : task;
    }

    private async Task ExecuteGuardedAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An action of {ViewModel} failed", GetType().Name);
            Notifications.ShowError(ex.Message);
        }
    }
}
