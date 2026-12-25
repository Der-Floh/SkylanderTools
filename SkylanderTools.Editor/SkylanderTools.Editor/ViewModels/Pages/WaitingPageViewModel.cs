namespace SkylanderTools.Editor.ViewModels.Pages;

/// <summary>The page that is shown in Portal Mode until a figure stands on the portal.</summary>
/// <param name="Document">Opens the figure.</param>
public sealed record WaitingPageViewModel(FigureDocumentViewModel Document);
