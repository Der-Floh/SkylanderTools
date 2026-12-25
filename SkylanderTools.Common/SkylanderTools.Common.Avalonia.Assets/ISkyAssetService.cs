using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Assets;

/// <summary>Finds the artwork that every app in the solution shares, as <c>avares://</c> paths.</summary>
public interface ISkyAssetService
{
    /// <summary>The picture of a figure, or a placeholder if it has none of its own.</summary>
    /// <param name="entry">The figure's catalog entry, or <see langword="null"/> for an unknown figure.</param>
    string GetFigureIcon(SkyObjectEntry? entry);

    /// <summary>The symbol of an element.</summary>
    string GetElementIcon(SkylanderElement element);

    /// <summary>The symbol of a figure type, or a placeholder if it has none.</summary>
    string GetTypeIcon(SkyObjectType type);

    /// <summary>The symbol of a figure subtype, or a placeholder if it has none.</summary>
    string GetSubTypeIcon(string subType);

    /// <summary>The picture of a hat, or <see langword="null"/> if it has none.</summary>
    string? GetHatIcon(int hatId);

    /// <summary>The picture of a trinket, or <see langword="null"/> if it has none.</summary>
    string? GetTrinketIcon(int trinketId);

    /// <summary>The picture of a trappable villain, or <see langword="null"/> if it has none.</summary>
    string? GetVillainIcon(int villainId);
}
