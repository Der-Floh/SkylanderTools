using System.Windows.Input;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>What to tell about the half of a SWAP Force figure that isn't open.</summary>
/// <param name="Text">What is missing, and how to get it.</param>
/// <param name="ActionText">The label of the button that opens the half, or <see langword="null"/> if a click can't do that.</param>
/// <param name="Command">Opens the half.</param>
public sealed record MissingHalfViewModel(string Text, string? ActionText = null, ICommand? Command = null);
