using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A half of an open SWAP Force figure.</summary>
/// <param name="Info">What the editor shows about it.</param>
/// <param name="Editor">Its editor.</param>
public sealed record SwapForceHalfViewModel(SwapForceHalfInfo Info, SkylanderEditorViewModel Editor);
