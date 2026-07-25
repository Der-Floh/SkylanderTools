namespace SkylanderTools.Common.Controller;

/// <summary>A game-controller input backend, raising semantic navigation events for controller-driven
/// UI. One implementation = one input library (e.g. SDL3). Adding a backend is purely additive:
/// register another <see cref="IControllerService"/> and the app picks it up; register none (as the
/// net48 shell does, where SDL3 isn't available) and controller support is simply inert.</summary>
/// <remarks>Events are raised from the backend's own polling thread - consumers that touch UI state
/// must marshal to their UI thread themselves.</remarks>
public interface IControllerService : IDisposable
{
    /// <summary>The user asked to toggle portal (controller navigation) mode.</summary>
    event EventHandler? PortalModeRequested;

    /// <summary>The user asked to leave portal mode.</summary>
    event EventHandler? PortalModeExited;

    /// <summary>The user moved the selection.</summary>
    event EventHandler<ControllerNavDirection>? NavigationMoved;

    /// <summary>The user confirmed the current selection (place/remove it on the portal).</summary>
    event EventHandler? SelectionConfirmed;

    /// <summary>The user asked for the selected figure's next variant.</summary>
    event EventHandler? NextVariantRequested;

    /// <summary>The user asked to switch to the previous game.</summary>
    event EventHandler? PreviousGameRequested;

    /// <summary>The user asked to switch to the next game.</summary>
    event EventHandler? NextGameRequested;

    /// <summary>Whether this backend actually initialized. False means it registered but its
    /// native dependencies (or the library's own init call) failed, distinct from no backend
    /// being registered at all - consumers can surface <see cref="UnavailableReason"/> to the user.</summary>
    bool IsAvailable { get; }

    /// <summary>Human-readable reason this backend is unavailable, or null while <see cref="IsAvailable"/> is true.</summary>
    string? UnavailableReason { get; }

    /// <summary>Optional URL the user can open to resolve the problem (e.g. a redistributable
    /// download page), or null if there's no actionable link for <see cref="UnavailableReason"/>.</summary>
    string? UnavailableActionUrl { get; }
}
