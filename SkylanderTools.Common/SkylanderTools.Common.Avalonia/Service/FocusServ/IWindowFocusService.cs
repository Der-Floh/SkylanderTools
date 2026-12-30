namespace SkylanderTools.Common.Avalonia.Service.FocusServ;

/// <summary>Takes the focus from a game and gives it back. An emulator that takes no input in the background leaves a controller to the app
/// in the meantime.</summary>
public interface IWindowFocusService
{
    /// <summary>Raised when the app loses the focus that it had since <see cref="Take"/>.</summary>
    event EventHandler? Lost;

    bool HasFocus { get; }

    /// <summary>Brings the app to the front, and remembers which window had the focus before.</summary>
    void Take();

    /// <summary>Gives the focus back to the window that it was taken from, unless the user has gone elsewhere in the meantime.</summary>
    void Return();
}
