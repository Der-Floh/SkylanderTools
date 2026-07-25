using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a Skylander figure's `.sky` save file.</summary>
/// <remarks>
/// The account-wide quest counters (<see cref="MonsterMasherProgress"/> through
/// <see cref="BadguyBasherProgress"/>, plus <see cref="ArenaArtistComplete"/> and
/// <see cref="HeroicChallengerComplete"/>) are distinct from <see cref="HeroicChallenges"/> - they
/// track global progress, not per-figure completion. The same packed block that stores them also
/// holds a per-character "unique quest" counter (e.g. Fire's "Bombadier" vs Water's "Waterfall"),
/// whose exact bit formula is element-dependent and overlapping in the underlying analysis, so it
/// is deliberately not implemented here pending re-verification against a real dump.
/// </remarks>
public sealed partial class SkylanderFile : SkyFile
{
    /// <summary>Total experience earned.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Level))]
    public partial uint Experience { get; set; }

    /// <summary>Gold currently held.</summary>
    [ObservableProperty]
    public partial ushort Gold { get; set; }

    /// <summary>Total time spent on the portal, in seconds.</summary>
    [ObservableProperty]
    public partial ushort TimeOnPortalSeconds { get; set; }

    /// <summary>The catalog id of the hat currently equipped.</summary>
    [ObservableProperty]
    public partial ushort HatEquipId { get; set; }

    /// <summary>The currently selected upgrade path.</summary>
    [ObservableProperty]
    public partial SkylanderSkillPath SkillPath { get; set; }

    /// <summary>Bitmask of purchased upgrades; see <see cref="UpgradesPurchasedCount"/> for the popcount.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpgradesPurchasedCount))]
    public partial byte UpgradesPurchased { get; set; }

    /// <summary>The figure's custom nickname, if set.</summary>
    [ObservableProperty]
    public partial string? Nickname { get; set; }

    /// <summary>Hero points earned.</summary>
    [ObservableProperty]
    public partial ushort HeroPoints { get; set; }

    /// <summary>Heroic Challenges completed, as a 50-bit mask.</summary>
    /// <remarks>The low 32 bits live at sectionBase+0x56, the remaining 18 at type4Base+0x12..+0x14 (only the low 2 bits of +0x14 belong to this field).</remarks>
    [ObservableProperty]
    public partial ulong HeroicChallenges { get; set; }

    /// <summary>When this figure was first played, if known.</summary>
    [ObservableProperty]
    public partial DateTime? FirstPlayed { get; set; }

    /// <summary>When this figure was last played, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastPlayed { get; set; }

    /// <summary>Account-wide "Monster Masher" quest progress, out of 1000 (10-bit). Also the real tool's raw "No. Killed" enemy count.</summary>
    [ObservableProperty]
    public partial ushort MonsterMasherProgress { get; set; }

    /// <summary>Account-wide "Battle Champ" quest progress, out of 10 (4-bit).</summary>
    [ObservableProperty]
    public partial byte BattleChampProgress { get; set; }

    /// <summary>Account-wide "Chow Hound" quest progress, out of 50 (6-bit).</summary>
    [ObservableProperty]
    public partial byte ChowHoundProgress { get; set; }

    /// <summary>Account-wide "Elementalist" quest progress, out of 7500 (13-bit).</summary>
    [ObservableProperty]
    public partial ushort ElementalistProgress { get; set; }

    /// <summary>Account-wide "Badguy Basher" quest progress, out of 1000 (12-bit, stored in its own dedicated bytes).</summary>
    [ObservableProperty]
    public partial ushort BadguyBasherProgress { get; set; }

    /// <summary>Whether the account-wide "Arena Artist" quest has been completed.</summary>
    [ObservableProperty]
    public partial bool ArenaArtistComplete { get; set; }

    /// <summary>Whether the account-wide "Heroic Challenger" quest has been completed.</summary>
    [ObservableProperty]
    public partial bool HeroicChallengerComplete { get; set; }

    /// <summary>The level corresponding to <see cref="Experience"/>.</summary>
    public int Level => SkylanderLevels.GetLevel(Experience);

    /// <summary>The number of upgrade slots unlocked in <see cref="UpgradesPurchased"/>.</summary>
    public int UpgradesPurchasedCount
    {
        get
        {
            var count = 0;
            for (var mask = UpgradesPurchased; mask != 0; mask >>= 1)
            {
                if ((mask & 1) != 0)
                    count++;
            }
            return count;
        }
    }

    internal SkylanderFile(byte[] rawData) : base(rawData) { }
}
