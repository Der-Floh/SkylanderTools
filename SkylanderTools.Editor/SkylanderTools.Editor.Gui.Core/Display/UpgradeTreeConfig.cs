using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Editor.Gui.Core.Display;

/// <summary>Shape of a figure's upgrade tree (base upgrade count, path depth, final/soul-gem slots),
/// varying by figure kind (regular, Swap Force, Imaginators Sensei/Villain).</summary>
public sealed class UpgradeTreeConfig
{
    /// <summary>Number of shared base upgrades before the tree splits.</summary>
    public int BaseUpgradeCount { get; init; } = 4;

    /// <summary>Number of upgrade slots in each branch path.</summary>
    public int PathDepth { get; init; } = 3;

    /// <summary>Whether the tree has a single final slot (e.g. Soul Gem).</summary>
    public bool HasFinalSlot { get; init; } = true;

    /// <summary>Label for the final slot.</summary>
    public string FinalSlotLabel { get; init; } = "Soul Gem";

    /// <summary>Short label for the final slot.</summary>
    public string FinalSlotAbbreviation { get; init; } = "SG";

    /// <summary>Label for path A's terminal slot, when the tree has per-path endings.</summary>
    public string? PathAEndLabel { get; init; }

    /// <summary>Label for path B's terminal slot, when the tree has per-path endings.</summary>
    public string? PathBEndLabel { get; init; }

    /// <summary>Short label for path A's terminal slot.</summary>
    public string? PathAEndAbbreviation { get; init; }

    /// <summary>Short label for path B's terminal slot.</summary>
    public string? PathBEndAbbreviation { get; init; }

    /// <summary>Whether a Wow Pow upgrade slot applies to this figure.</summary>
    public bool ShowWowPow { get; init; }

    /// <summary>Resolves the tree shape for a figure from its catalog entry and the catalog.</summary>
    /// <param name="entry">The figure's catalog entry, or <see langword="null"/>.</param>
    /// <param name="repository">The catalog used for Wow Pow eligibility.</param>
    public static UpgradeTreeConfig Resolve(SkyObjectEntry? entry, ISkylanderRepository repository)
    {
        // Imaginators
        if (entry is SkylanderEntry { SubType: SkylanderSubType.Sensei or SkylanderSubType.Villain })
        {
            return new UpgradeTreeConfig
            {
                PathDepth = 4,
                HasFinalSlot = false,
                PathAEndLabel = "Soul Gem",
                PathBEndLabel = "Sky-Chi",
                PathAEndAbbreviation = "SG",
                PathBEndAbbreviation = "SC",
            };
        }

        var showWowPow = entry is not null && IsWowPowEligible(entry, repository);

        // SwapForce
        if (entry is SkylanderEntry { SubType: SkylanderSubType.Swappable })
            return new UpgradeTreeConfig { BaseUpgradeCount = 3, PathDepth = 2, HasFinalSlot = true, ShowWowPow = showWowPow };

        return new UpgradeTreeConfig { ShowWowPow = showWowPow };
    }

    private static bool IsWowPowEligible(SkyObjectEntry entry, ISkylanderRepository repository)
    {
        if (entry.Game is not { } currentGame)
            return false;

        var currentGameData = repository.Games.FirstOrDefault(g => g.Game == currentGame);
        if (currentGameData is null || !currentGameData.SupportsWowPow)
            return false;

        // LightCore figures never get a Wow Pow, regardless of game/returning-figure status.
        if (entry.Variants.Contains("LightCore"))
            return false;

        var earliestGame = repository.GetAllSkyFiles<SkylanderEntry>()
            .Where(e => e.BaseName == entry.BaseName)
            .Select(e => e.Game)
            .Where(g => g is not null)
            .Select(g => g!.Value)
            .DefaultIfEmpty(currentGame)
            .Min();

        return earliestGame < currentGame;
    }
}
