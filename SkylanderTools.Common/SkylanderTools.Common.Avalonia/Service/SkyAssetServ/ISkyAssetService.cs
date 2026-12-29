using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Avalonia.Service.SkyAssetServ;

/// <summary>Finds the artwork of the figures: pictures by their name in the picture store, symbols by their path.</summary>
public interface ISkyAssetService
{
    /// <summary>The picture of a figure, or a placeholder if it has none of its own.</summary>
    /// <param name="entry">The figure's catalog entry, or <see langword="null"/> for an unknown figure.</param>
    string GetFigurePicture(SkyObjectEntry? entry);

    /// <summary>The picture of a SWAP Force figure, put together from those of its halves. The one that is missing is a grey shape.</summary>
    string GetSwapForcePicture(SwapForceFigure figure);

    /// <summary>The portrait of the character that a half of a SWAP Force figure belongs to.</summary>
    string GetPortrait(SkylanderEntry half);

    /// <summary>The picture of nothing but a half of a SWAP Force figure, at its place in the picture of the whole figure.</summary>
    string GetHalfPicture(SkylanderEntry half);

    /// <summary>The symbol of an element.</summary>
    string GetElementSymbol(SkylanderElement element);

    /// <summary>The symbol of a figure type, or a placeholder if it has none.</summary>
    string GetTypeSymbol(SkyObjectType type);

    /// <summary>The symbol of a figure subtype, or a placeholder if it has none.</summary>
    string GetSubTypeSymbol(string subType);

    /// <summary>The symbol of a game, which is that of the figures it introduced.</summary>
    string GetGameSymbol(SkylanderGame game);

    /// <summary>The picture of a hat, or <see langword="null"/> if it has none.</summary>
    /// <param name="hatId">The number of the hat.</param>
    /// <param name="design">The design to show. A hat that no later game changed has the same picture in both.</param>
    string? GetHatPicture(int hatId, HatDesign design);

    /// <summary>The picture of a performance mod, or <see langword="null"/> if it has none.</summary>
    /// <param name="vehicleId">The character id of the vehicle.</param>
    /// <param name="mod">The place of the mod among the performance mods of the vehicle.</param>
    string? GetPerformanceModPicture(int vehicleId, int mod);

    /// <summary>The picture of a specialty mod, or <see langword="null"/> if it has none.</summary>
    /// <param name="vehicleId">The character id of the vehicle.</param>
    /// <param name="mod">The place of the mod among the specialty mods of the vehicle.</param>
    string? GetSpecialtyModPicture(int vehicleId, int mod);

    /// <summary>The picture of a horn, or <see langword="null"/> if it has none. It is the same for all vehicles.</summary>
    /// <param name="horn">The place of the horn among the horns of a vehicle.</param>
    string? GetHornPicture(int horn);

    /// <summary>The picture of an upgrade, or <see langword="null"/> if it has none.</summary>
    /// <param name="skylanderId">The first of the character ids that the Skylander has.</param>
    /// <param name="upgrade">The place of the upgrade, for example <c>5A</c> for the first one of the first path.</param>
    string? GetUpgradePicture(int skylanderId, string upgrade);

    /// <summary>The picture of a part, power or sound of a self-made Imaginator, or <see langword="null"/> if it has none.</summary>
    /// <param name="part">Where the choice is stored.</param>
    /// <param name="id">The chosen value, or <see langword="null"/> for the sign that nothing was chosen.</param>
    string? GetImaginatorPartPicture(CyosField part, int? id);

    /// <summary>The picture of a trinket, or <see langword="null"/> if it has none.</summary>
    string? GetTrinketPicture(int trinketId);

    /// <summary>The picture of a trappable villain, or <see langword="null"/> if it has none.</summary>
    string? GetVillainPicture(int villainId);
}
