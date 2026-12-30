using SkylanderTools.Common.Controller;

namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class ControllerSettings
{
    /// <summary>The button that switches between the game and the app.</summary>
    public ControllerButton OpenButton { get; set; } = ControllerButton.Start;

    /// <summary>Whether the user has read how to keep the game from getting the inputs that are meant for the app.</summary>
    public bool IsBackgroundInputExplained { get; set; }
}
