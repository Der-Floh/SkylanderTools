namespace SkylanderTools.Common.Controller;

/// <summary>A source of controller input. One implementation covers one input library (e.g. SDL3). Adding
/// one is purely additive: register another <see cref="IControllerService"/> and the app picks it up;
/// register none and the app simply has no controller support.</summary>
public interface IControllerService : IDisposable
{
    /// <summary>Raised when the user presses a button or moves a stick. Fires on a background thread -
    /// marshal to the UI thread yourself.</summary>
    event EventHandler<ControllerAction>? ActionPerformed;

    /// <summary>Why the input library could not be started, or <see langword="null"/> if it works.</summary>
    string? UnavailableReason { get; }

    /// <summary>A web page that helps with <see cref="UnavailableReason"/>, or <see langword="null"/> if there
    /// is none.</summary>
    string? UnavailableActionUrl { get; }
}
