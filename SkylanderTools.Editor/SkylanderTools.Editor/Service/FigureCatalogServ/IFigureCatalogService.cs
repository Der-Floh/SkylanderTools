using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>Prepares the catalog for the editor: names, pictures and dropdown choices.</summary>
public interface IFigureCatalogService
{
    /// <summary>Describes the identity of a loaded figure.</summary>
    /// <param name="file">The loaded figure.</param>
    FigureInfo GetInfo(SkyFile file);

    /// <summary>Describes the identity of a figure in the catalog.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    FigureInfo GetInfo(SkyObjectEntry entry);

    /// <summary>Describes the identity of a whole SWAP Force figure.</summary>
    /// <param name="figure">Its halves.</param>
    /// <param name="isCorrupted">Whether the checksums of a half are wrong.</param>
    FigureInfo GetInfo(SwapForceFigure figure, bool isCorrupted);

    /// <summary>Describes a half of a SWAP Force figure.</summary>
    SwapForceHalfInfo GetHalfInfo(SkylanderEntry half);

    /// <summary>Gets the hats a figure can wear, starting with "No Hat", in the design that the user chose.</summary>
    /// <param name="upToGame">If set, only hats from this game and earlier are returned.</param>
    IReadOnlyList<FigureOption> GetHats(SkylanderGame? upToGame = null);

    /// <summary>Finds the symbol of a game.</summary>
    string GetGameSymbol(SkylanderGame game);

    /// <summary>Gets the trinkets a figure can wear.</summary>
    IReadOnlyList<FigureOption> GetTrinkets();

    /// <summary>Gets the villains a trap can hold by name, starting with "None".</summary>
    IReadOnlyList<FigureOption> GetVillains();

    /// <summary>Gets the battle classes of Imaginators.</summary>
    IReadOnlyList<FigureOption> GetBattleClasses();

    /// <summary>Finds a battle class by its number.</summary>
    BattleClassEntry? FindBattleClass(int id);

    /// <summary>Gets the weapons and powers of a battle class.</summary>
    BattleClassOptions GetBattleClassOptions(int id);

    /// <summary>Gets the Elemental Powers of an element.</summary>
    IReadOnlyList<FigureOption> GetElementalPowers(SkylanderElement? element);

    /// <summary>Gets the parts and sounds that every self-made Imaginator can have.</summary>
    ImaginatorOptions GetImaginatorOptions();

    /// <summary>Gets the elements that can be stored for 3D-printed Imaginators.</summary>
    IReadOnlyList<FigureOption> GetImaginatorElements();

    /// <summary>Gets the choices for the looks of a vehicle.</summary>
    VehicleOptions GetVehicleOptions();

    /// <summary>Gets the mods that fit on a vehicle, or <see langword="null"/> if it has none.</summary>
    /// <param name="entry">The vehicle's catalog entry, or <see langword="null"/> for an unknown vehicle.</param>
    VehicleModOptions? GetVehicleMods(SkyObjectEntry? entry);

    /// <summary>Gets every Heroic Challenge, in the order of their completion bits.</summary>
    IReadOnlyList<HeroicChallengeInfo> GetHeroicChallenges();

    /// <summary>Gets the quests that a game gives a figure, or none if it has none for it.</summary>
    IReadOnlyList<QuestEntry> GetQuests(SkylanderGame game, SkyObjectEntry? entry);

    /// <summary>Gets the upgrades a figure offers. If their names aren't known, they are numbered.</summary>
    /// <param name="entry">The figure's catalog entry, or <see langword="null"/> for an unknown figure.</param>
    UpgradeTree GetUpgradeTree(SkyObjectEntry? entry);
}
