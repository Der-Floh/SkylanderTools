namespace SkylanderTools.Common.Avalonia.Service.SetupServ;

/// <summary>Installs an app that runs from a downloaded file for the current user, and uninstalls it again. Windows has a setup of its own
/// for that.</summary>
public interface IAppSetup
{
    /// <summary>Whether this copy can be installed and isn't yet.</summary>
    bool CanInstall { get; }

    /// <summary>Whether <see cref="Install"/> has installed this copy.</summary>
    bool IsInstalled { get; }

    /// <summary>The folder for installed apps, or <see langword="null"/> if this copy can't be installed.</summary>
    string? InstallFolder { get; }

    /// <summary>Moves the app to <see cref="InstallFolder"/> and adds it to the app menu.</summary>
    void Install();

    /// <summary>Deletes the app and its entry in the app menu. What it has stored stays.</summary>
    void Uninstall();
}
