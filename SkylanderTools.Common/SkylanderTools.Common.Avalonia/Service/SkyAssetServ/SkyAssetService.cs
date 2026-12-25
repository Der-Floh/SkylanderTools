using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Service.SkyAssetServ;

/// <inheritdoc cref="ISkyAssetService"/>
public sealed class SkyAssetService(IPictureStore pictures) : ISkyAssetService
{
    private const string SymbolsUri = "avares://SkylanderTools.Common.Avalonia/Assets/Symbols/";
    private const string PlaceholderPicture = "Placeholder.webp";
    private const string PlaceholderSymbol = SymbolsUri + "Placeholder.svg";

    public string GetFigurePicture(SkyObjectEntry? entry) => (entry is null ? null : FindPicture(entry.IconPath)) ?? PlaceholderPicture;

    public string GetElementSymbol(SkylanderElement element) => $"{SymbolsUri}Elements/{element}.svg";

    public string GetTypeSymbol(SkyObjectType type) => FindSymbol($"Types/{type}.svg");

    public string GetSubTypeSymbol(string subType) => FindSymbol($"SubTypes/{subType}.svg");

    public string? GetHatPicture(int hatId) => FindPicture($"Hat/{hatId}.webp");

    public string? GetTrinketPicture(int trinketId) => FindPicture($"Trinkets/{trinketId}.webp");

    public string? GetVillainPicture(int villainId) => FindPicture($"Villains/{villainId}.webp");

    private string? FindPicture(string name) => pictures.Contains(name) ? name : null;

    private static string FindSymbol(string name) => AssetLoader.Exists(new Uri(SymbolsUri + name)) ? SymbolsUri + name : PlaceholderSymbol;
}
