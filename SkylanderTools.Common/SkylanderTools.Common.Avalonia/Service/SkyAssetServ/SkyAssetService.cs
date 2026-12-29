using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Controls;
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

    public string GetFigurePicture(SkyObjectEntry? entry) => entry switch
    {
        null => PlaceholderPicture,
        SkylanderEntry { Half: not null } half => GetSwapForcePicture(SwapForceFigure.From(half)),
        _ => FindIcon(entry),
    };

    // From the back to the front: the belt covers the seam between the halves.
    public string GetSwapForcePicture(SwapForceFigure figure)
    {
        var top = figure.Top?.Id ?? figure.Bottom?.OtherHalfId;
        var bottom = figure.Bottom?.Id ?? figure.Top?.OtherHalfId;
        string?[] layers =
        [
            $"Frame_{GetFrame(figure.Top)}_Top",
            $"Frame_{GetFrame(figure.Bottom)}_Bottom",
            figure.Bottom is null ? $"{bottom}_Missing" : $"{bottom}",
            figure.Top is null ? $"{top}_Missing" : $"{top}",
            figure.Bottom is null ? null : $"{bottom}_Belt",
        ];
        var pictures = layers.OfType<string>().Select(FindSwapForcePicture).ToList();
        return pictures.Contains(null) ? PlaceholderPicture : string.Join(PictureCache.LayerSeparator, pictures);
    }

    public string GetPortrait(SkylanderEntry half) => FindIcon(half);

    public string GetHalfPicture(SkylanderEntry half) => FindSwapForcePicture($"{half.Id}") ?? PlaceholderPicture;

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

    private static string GetFrame(SkyObjectEntry? half) => half?.Element?.ToString() ?? "None";

    private string FindIcon(SkyObjectEntry entry) => FindPicture(entry.IconPath) ?? PlaceholderPicture;

    private string? FindSwapForcePicture(string name) => FindPicture($"SwapForce/{name}.webp");

    private string? FindPicture(string name) => pictures.Contains(name) ? name : null;

    private static string FindSymbol(string name)
    {
        var path = $"{SymbolsUri}{name}.svg";
        return AssetLoader.Exists(new Uri(path)) ? path : PlaceholderSymbol;
    }
}
