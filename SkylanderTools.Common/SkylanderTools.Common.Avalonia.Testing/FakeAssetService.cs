using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Names the pictures without looking them up, which only works in a running app.</summary>
public sealed class FakeAssetService : ISkyAssetService
{
    public string GetFigurePicture(SkyObjectEntry? entry) => entry?.IconPath ?? "placeholder";

    public string GetSwapForcePicture(SwapForceFigure figure) => $"{figure.Top?.Id}+{figure.Bottom?.Id}";

    public string GetPortrait(SkylanderEntry half) => half.IconPath;

    public string GetHalfPicture(SkylanderEntry half) => $"{half.Id}";

    public string GetElementSymbol(SkylanderElement element) => element.ToString();

    public string GetTypeSymbol(SkyObjectType type) => type.ToString();

    public string GetSubTypeSymbol(string subType) => subType;

    public string GetGameSymbol(SkylanderGame game) => game.ToString();

    public string? GetHatPicture(int hatId, HatDesign design) => $"{design} {hatId}";

    public string? GetPerformanceModPicture(int vehicleId, int mod) => null;

    public string? GetSpecialtyModPicture(int vehicleId, int mod) => null;

    public string? GetHornPicture(int horn) => null;

    public string? GetUpgradePicture(int skylanderId, string upgrade) => null;

    public string? GetImaginatorPartPicture(CyosField part, int? id) => $"{part} {id}";

    public string? GetTrinketPicture(int trinketId) => null;

    public string? GetVillainPicture(int villainId) => $"Villain {villainId}";
}
