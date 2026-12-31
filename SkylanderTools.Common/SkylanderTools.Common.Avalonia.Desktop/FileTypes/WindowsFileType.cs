using System.Runtime.Versioning;
using System.Security;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Registers the app for .sky files on Windows. A release comes with a library that lets Windows Explorer show the figure of each file: it names
/// the icons for the small views and has the app draw the thumbnails for the large ones.</summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsFileType(
    AppInfo app,
    ExplorerSetup setup,
    ExplorerFolder folder,
    FigureFileRegistration registration,
    FigureIcons icons,
    IWindowsShell shell,
    ILogger<WindowsFileType> logger) : IFileTypeService, IDisposable
{
    private CancellationTokenSource _completion = new();

    public bool IsSupported => true;

    public bool IsAutomatic => setup.IsInstalled;

    public bool IsRegistered => string.Equals(registration.ProgramPath, setup.ProgramPath, StringComparison.OrdinalIgnoreCase);

    public bool IsOtherAppChosen => IsRegistered && shell.FindFileType(SkyFile.FileExtension) is { } type && type != registration.TypeName;

    public string SystemSettingsUrl => $"ms-settings:defaultapps?registeredAppUser={app.PackageName}";

    /// <summary>Making the icons of all figures, which takes some seconds and goes on after <see cref="Register"/>.</summary>
    internal Task Completion { get; private set; } = Task.CompletedTask;

    // A portable copy may only run for once, so it doesn't take the files away from another copy by itself.
    private bool IsLeftToOtherCopy => !setup.IsInstalled && !IsRegistered && File.Exists(registration.ProgramPath);

    public void Register(bool replacesOtherApp = false)
    {
        if (!replacesOtherApp && IsLeftToOtherCopy)
            return;

        StopCompletion();
        folder.Prepare();
        if (!IsRegistered)
            registration.Remove();

        // After an update, the library and the icons of the last version stay in use until the new icons are complete.
        if (!IsRegistered || !File.Exists(registration.LibraryPath))
            WriteRegistration(replacesOtherApp, hasNewIcons: false);
        Completion = Task.Run(() => CompleteAsync(replacesOtherApp, _completion.Token));
    }

    public void Unregister()
    {
        StopCompletion();
        if (!IsRegistered)
            return;

        registration.Remove();
        shell.NotifyFileTypesChanged();
        folder.Delete();
    }

    public void Dispose()
    {
        StopCompletion();
        _completion.Dispose();
    }

    private async Task CompleteAsync(bool replacesOtherApp, CancellationToken cancellationToken)
    {
        try
        {
            var hasNewIcons = folder.LibraryPath is not null && await icons.DrawMissingAsync(folder.Location, cancellationToken);
            WriteRegistration(replacesOtherApp, hasNewIcons);
            folder.DeleteOtherVersions();
        }
        catch (OperationCanceledException)
        {
            logger.LogDebug("The remaining icons are made at the next start");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            logger.LogWarning(ex, "The icons of the figures could not be completed");
        }
    }

    private void WriteRegistration(bool replacesOtherApp, bool hasNewIcons)
    {
        if (registration.Write(setup.ProgramPath, folder.IconPath, folder.LibraryPath, replacesOtherApp) || hasNewIcons)
            shell.NotifyFileTypesChanged();
    }

    private void StopCompletion()
    {
        _completion.Cancel();
        Completion.Wait();
        _completion.Dispose();
        _completion = new CancellationTokenSource();
    }
}
