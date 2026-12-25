using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Names the pictures without looking them up, which only works in a running app.</summary>
internal sealed class FakeAssetService : ISkyAssetService
{
    public string GetFigureIcon(SkyObjectEntry? entry) => entry?.IconPath ?? "placeholder";

    public string GetElementIcon(SkylanderElement element) => element.ToString();

    public string GetTypeIcon(SkyObjectType type) => type.ToString();

    public string GetSubTypeIcon(string subType) => subType;

    public string? GetHatIcon(int hatId) => null;

    public string? GetTrinketIcon(int trinketId) => null;

    public string? GetVillainIcon(int villainId) => null;
}
