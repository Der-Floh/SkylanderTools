namespace SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

/// <summary>What the editor shows about the identity of a figure.</summary>
/// <param name="Name">The figure's name, or a placeholder for an unknown figure.</param>
/// <param name="IconPath">The path of the figure's picture.</param>
/// <param name="Element">The element's name, or "N/A".</param>
/// <param name="ElementIconPath">The path of the element's symbol, or <see langword="null"/> if there is no element.</param>
/// <param name="Series">The title of the game the figure was made for, or "N/A".</param>
/// <param name="Variant">The variant tags, or "None".</param>
/// <param name="IsCorrupted">Whether the checksums of the loaded file are wrong.</param>
public sealed record FigureInfo(
    string Name,
    string IconPath,
    string Element,
    string? ElementIconPath,
    string Series,
    string Variant,
    bool IsCorrupted);
