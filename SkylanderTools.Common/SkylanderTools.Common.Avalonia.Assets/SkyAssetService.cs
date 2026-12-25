using Avalonia.Platform;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Assets;

/// <inheritdoc cref="ISkyAssetService"/>
public sealed class SkyAssetService : ISkyAssetService
{
    private const string BaseUri = "avares://SkylanderTools.Common.Avalonia.Assets/Assets/SkyAssets/";
    private const string PlaceholderPicture = BaseUri + "_MiscIcons/BlankSymbol.webp";
    private const string PlaceholderSymbol = BaseUri + "_MiscIcons/BlankSymbol.svg";

    /// <inheritdoc/>
    public string GetFigureIcon(SkyObjectEntry? entry)
        => (entry is null ? null : FindAsset(entry.IconPath)) ?? PlaceholderPicture;

    /// <inheritdoc/>
    public string GetElementIcon(SkylanderElement element)
        => $"{BaseUri}_Elements/{element.ToString().ToLowerInvariant()}.svg";

    /// <inheritdoc/>
    public string GetTypeIcon(SkyObjectType type) => FindAsset($"_Types/{type}.svg") ?? PlaceholderSymbol;

    /// <inheritdoc/>
    public string GetSubTypeIcon(string subType) => FindAsset($"_SubTypes/{subType}.svg") ?? PlaceholderSymbol;

    /// <inheritdoc/>
    public string? GetHatIcon(int hatId) => FindAsset($"Hat/{hatId}.webp");

    /// <inheritdoc/>
    public string? GetTrinketIcon(int trinketId) => FindAsset($"Trinkets/{trinketId}.webp");

    /// <inheritdoc/>
    public string? GetVillainIcon(int villainId) => FindAsset($"Villains/{villainId}.webp");

    private static string? FindAsset(string relativePath)
    {
        var path = BaseUri + relativePath;
        return AssetLoader.Exists(new Uri(path)) ? path : null;
    }
}
