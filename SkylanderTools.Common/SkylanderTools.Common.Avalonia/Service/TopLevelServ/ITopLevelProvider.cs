using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Service.TopLevelServ;

/// <summary>Holds the app's root <see cref="TopLevel"/> so services can reach window-scoped APIs
/// (storage, activation) without a direct window reference.</summary>
public interface ITopLevelProvider
{
    /// <summary>Records the root top-level once it's attached.</summary>
    /// <param name="topLevel">The app's root top-level (window or embedded control).</param>
    void SetTopLevel(TopLevel topLevel);

    /// <summary>Returns the recorded top-level, throwing if it hasn't been set yet.</summary>
    TopLevel GetTopLevel();

    /// <summary>Brings the main window to the foreground, if the top-level is a window.</summary>
    void ActivateMainWindow();
}
