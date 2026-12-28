using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Avalonia.Service.SkyAssetServ;

/// <inheritdoc cref="ISkyAssetService"/>
public sealed class SkyAssetService(IPictureStore pictures) : ISkyAssetService
{
    private const string SymbolsUri = "avares://SkylanderTools.Common.Avalonia/Assets/Icons/Skylanders/";
    private const string PlaceholderPicture = "Placeholder.webp";
    private const string PlaceholderSymbol = SymbolsUri + "Placeholder.svg";

    public string GetFigurePicture(SkyObjectEntry? entry) => (entry is null ? null : FindPicture(entry.IconPath)) ?? PlaceholderPicture;

    public string GetElementSymbol(SkylanderElement element) => $"{SymbolsUri}Elements/{element}.svg";

    public string GetTypeSymbol(SkyObjectType type) => FindSymbol(type switch
    {
        SkyObjectType.Item => nameof(ItemSubType.MagicItem),
        _ => type.ToString(),
    });

    public string GetSubTypeSymbol(string subType) => FindSymbol(subType switch
    {
        nameof(SkylanderSubType.Mini) => nameof(SkylanderSubType.Sidekick),
        _ => subType,
    });

    public string GetGameSymbol(SkylanderGame game) => game switch
    {
        SkylanderGame.SpyrosAdventure => GetTypeSymbol(SkyObjectType.Skylander),
        SkylanderGame.Giants => GetSubTypeSymbol(nameof(SkylanderSubType.Giant)),
        SkylanderGame.SwapForce => GetSubTypeSymbol(nameof(SkylanderSubType.Swappable)),
        SkylanderGame.TrapTeam => GetTypeSymbol(SkyObjectType.Trap),
        SkylanderGame.Superchargers => GetTypeSymbol(SkyObjectType.Vehicle),
        SkylanderGame.Imaginators => GetSubTypeSymbol(nameof(SkylanderSubType.Sensei)),
        _ => throw new NotSupportedException($"Unsupported game: {game}"),
    };

    public string? GetHatPicture(int hatId, HatDesign design)
        => (design == HatDesign.Original ? FindPicture($"Hat/Original/{hatId}.webp") : null) ?? FindPicture($"Hat/{hatId}.webp");

    public string? GetPerformanceModPicture(int vehicleId, int mod) => FindPicture($"VehicleMods/{vehicleId}_Performance_{mod}.webp");

    public string? GetSpecialtyModPicture(int vehicleId, int mod) => FindPicture($"VehicleMods/{vehicleId}_Specialty_{mod}.webp");

    public string? GetHornPicture(int horn) => FindPicture($"VehicleMods/Horn_{horn}.webp");

    public string? GetUpgradePicture(int skylanderId, string upgrade) => FindPicture($"Upgrades/{skylanderId}_{upgrade}.webp");

    public string? GetImaginatorPartPicture(CyosField part, int? id) => FindPicture($"ImaginatorParts/{(id is null ? "None" : $"{part}_{id}")}.webp");

    public string? GetTrinketPicture(int trinketId) => FindPicture($"Trinkets/{trinketId}.webp");

    public string? GetVillainPicture(int villainId) => FindPicture($"Villains/{villainId}.webp");

    private string? FindPicture(string name) => pictures.Contains(name) ? name : null;

    private static string FindSymbol(string name)
    {
        var path = $"{SymbolsUri}{name}.svg";
        return AssetLoader.Exists(new Uri(path)) ? path : PlaceholderSymbol;
    }
}
