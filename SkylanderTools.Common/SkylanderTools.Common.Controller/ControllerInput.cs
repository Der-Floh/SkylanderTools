namespace SkylanderTools.Common.Controller;

/// <summary>An input of the user.</summary>
/// <param name="Action">What the user asked for.</param>
/// <param name="Layout">The buttons of the controller that was used.</param>
public readonly record struct ControllerInput(ControllerAction Action, ControllerLayout Layout);
