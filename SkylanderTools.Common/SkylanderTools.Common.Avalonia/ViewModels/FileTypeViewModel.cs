using System.ComponentModel;
using System.Security;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>Lets the user decide whether .sky files open in the app and show their figures. An installed app does so until it is told otherwise.</summary>
public sealed partial class FileTypeViewModel(
    IFileTypeService fileType,
    ISettingsService settings,
    ILauncherService launcher,
    INotificationService notifications,
    ILogger<FileTypeViewModel> logger) : ViewModelBase(notifications, logger)
{
    private readonly SemaphoreSlim _running = new(1, 1);

    public bool IsAvailable => fileType.IsSupported;

    public bool OpensFiles
    {
        get => IsAvailable && (settings.Current.Setup.OpensFigureFiles ?? fileType.IsAutomatic);
        set
        {
            if (value != OpensFiles)
                ChangeCommand.Execute(value);
        }
    }

    /// <summary>Whether only the user can make the files open in the app.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenSystemSettingsCommand))]
    public partial bool NeedsSystemSettings { get; private set; }

    /// <summary>Registers an app that is new here, or brings the registration of an earlier version up to date.</summary>
    public async Task UpdateAsync()
    {
        try
        {
            if (OpensFiles)
                await RunAloneAsync(() => fileType.Register());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or Win32Exception)
        {
            logger.LogWarning(ex, "The app could not be registered for .sky files");
        }
        Refresh();
    }

    /// <summary>Removes the registration of an app that is about to be uninstalled.</summary>
    public Task RemoveAsync() => IsAvailable ? RunAloneAsync(fileType.Unregister) : Task.CompletedTask;

    [RelayCommand]
    private Task Change(bool opensFiles) => RunGuardedAsync(async () =>
    {
        settings.Change(current => current.Setup.OpensFigureFiles = opensFiles);
        try
        {
            await RunAloneAsync(() => Apply(opensFiles));
        }
        catch
        {
            settings.Change(current => current.Setup.OpensFigureFiles = !opensFiles);
            throw;
        }
        finally
        {
            Refresh();
        }
    });

    private void Apply(bool opensFiles)
    {
        if (opensFiles)
            fileType.Register(replacesOtherApp: true);
        else
            fileType.Unregister();
    }

    [RelayCommand(CanExecute = nameof(NeedsSystemSettings))]
    private Task OpenSystemSettings() => RunGuardedAsync(() => launcher.OpenUrlAsync(fileType.SystemSettingsUrl!));

    private async Task RunAloneAsync(Action action)
    {
        await _running.WaitAsync();
        try
        {
            await Task.Run(action);
        }
        finally
        {
            _running.Release();
        }
    }

    private void Refresh()
    {
        NeedsSystemSettings = OpensFiles && fileType.SystemSettingsUrl is not null && fileType.IsOtherAppChosen;
        OnPropertyChanged(nameof(IsAvailable));
        OnPropertyChanged(nameof(OpensFiles));
    }
}
