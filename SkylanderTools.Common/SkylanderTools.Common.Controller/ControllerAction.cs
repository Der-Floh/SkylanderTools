namespace SkylanderTools.Common.Controller;

/// <summary>What the user asked for with a controller.</summary>
public enum ControllerAction
{
    /// <summary>Start or end the use of the app with the controller.</summary>
    TogglePortalMode,

    /// <summary>End the use of the app with the controller.</summary>
    ExitPortalMode,

    /// <summary>Move the selection up one row.</summary>
    MoveUp,

    /// <summary>Move the selection down one row.</summary>
    MoveDown,

    /// <summary>Move the selection left one column.</summary>
    MoveLeft,

    /// <summary>Move the selection right one column.</summary>
    MoveRight,

    /// <summary>Place the selected figure on the portal, or remove it.</summary>
    Confirm,

    /// <summary>Show the next variant of the selected figure.</summary>
    NextVariant,

    /// <summary>Pick another half for a SWAP Force figure on the portal.</summary>
    SwapHalf,

    /// <summary>Switch to the previous game.</summary>
    PreviousGame,

    /// <summary>Switch to the next game.</summary>
    NextGame,
}
