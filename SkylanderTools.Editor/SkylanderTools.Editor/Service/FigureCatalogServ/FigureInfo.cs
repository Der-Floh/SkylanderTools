using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>What the editor shows about the identity of a figure.</summary>
/// <param name="Name">The figure's name, or a placeholder for an unknown figure.</param>
/// <param name="Picture">The name of the figure's picture.</param>
/// <param name="Element">The element, or <see langword="null"/> if there is none.</param>
/// <param name="ElementSymbol">The path of the element's symbol, or <see langword="null"/> if there is no element.</param>
/// <param name="TypeName">A short name of the figure's type.</param>
/// <param name="TypeSymbol">The path of the type's symbol, or <see langword="null"/> for an unknown figure.</param>
/// <param name="Series">The title of the game the figure was made for, or "N/A".</param>
/// <param name="Variant">The variant tags, or "None".</param>
/// <param name="IsCorrupted">Whether the checksums of the loaded file are wrong.</param>
public sealed record FigureInfo(
    string Name,
    string Picture,
    SkylanderElement? Element,
    string? ElementSymbol,
    string TypeName,
    string? TypeSymbol,
    string Series,
    string Variant,
    bool IsCorrupted)
{
    /// <summary>The element and the game in one line, where there is no room for more.</summary>
    public string Summary => Element is null ? Series : $"{Element} · {Series}";
}
