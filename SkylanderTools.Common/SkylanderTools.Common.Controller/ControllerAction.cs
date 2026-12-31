namespace SkylanderTools.Common.Controller;

/// <summary>What the user asked for with a controller.</summary>
public enum ControllerAction
{
    /// <summary>Start or end the use of the app with the controller. Comes when the button is let go, so that the app that gets the focus
    /// then doesn't see the rest of the press.</summary>
    TogglePortalMode,

    /// <summary>Go back: from the editor to the figures, and from there to the game. Comes when the button is let go as well.</summary>
    ExitPortalMode,

    /// <summary>Move the selection up one row.</summary>
    MoveUp,

    /// <summary>Move the selection down one row.</summary>
    MoveDown,

    /// <summary>Move the selection left one column.</summary>
    MoveLeft,

    /// <summary>Move the selection right one column.</summary>
    MoveRight,

    /// <summary>Scroll up, or move the selection where there is one for everything.</summary>
    ScrollUp,

    /// <summary>Scroll down, or move the selection where there is one for everything.</summary>
    ScrollDown,

    /// <summary>Place the selected figure on the portal, or remove it. In the editor, press what is selected.</summary>
    Confirm,

    /// <summary>Show the next variant of the selected figure.</summary>
    NextVariant,

    /// <summary>Edit the selected figure. In the editor, save it.</summary>
    Edit,

    /// <summary>Pick another top half for a SWAP Force figure on the portal.</summary>
    SwapTop,

    /// <summary>Pick another bottom half for a SWAP Force figure on the portal.</summary>
    SwapBottom,

    /// <summary>Switch to the previous game or page.</summary>
    Previous,

    /// <summary>Switch to the next game or page.</summary>
    Next,
}
