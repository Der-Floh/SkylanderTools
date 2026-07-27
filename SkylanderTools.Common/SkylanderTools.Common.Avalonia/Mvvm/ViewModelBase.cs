using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Utilities;

namespace SkylanderTools.Common.Avalonia.Mvvm;

/// <summary>Marker interface for app view models, used by the <c>ViewLocator</c> to match them.</summary>
public interface IViewModelBase { }

/// <summary>Base class for view models: observable-object support plus guarded async execution that
/// surfaces failures as error notifications.</summary>
public abstract class ViewModelBase : ObservableObject, IViewModelBase
{
    private readonly INotificationService? _notificationService;

    /// <summary>Creates a view model without notification support (e.g. design-time).</summary>
    protected ViewModelBase() { }

    /// <summary>Creates a view model that reports guarded-execution failures via the notification service.</summary>
    /// <param name="notificationService">The service used to show error toasts on failure.</param>
    protected ViewModelBase(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    /// <summary>Set <paramref name="browserFireAndForget"/> for any command whose <paramref name="action"/>
    /// can open a file/folder picker. Non-Chromium browsers never resolve the picker's Task when the
    /// user cancels it, which would otherwise leave the owning AsyncRelayCommand stuck "running"
    /// forever (button permanently disabled). With the flag set, this returns a completed Task
    /// immediately on browser while the real work still runs to completion in the background.</summary>
    public Task RunGuardedAsync(Func<Task> action, bool browserFireAndForget = false)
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
            _notificationService?.ShowError(ex.Message);
        }
    }
}
