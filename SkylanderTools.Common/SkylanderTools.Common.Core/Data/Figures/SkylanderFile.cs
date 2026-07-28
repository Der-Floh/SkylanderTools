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
    public partial uint TimeOnPortalSeconds { get; set; }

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

    /// <summary>Heroic Challenges completed, as a 56-bit mask (32 Spyro's Adventure + 24 Giants).</summary>
    /// <remarks>The low 32 bits (SSA) live at sectionBase+0x56; the high 24 bits (Giants) at type4Base+0x12..+0x14.</remarks>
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

    /// <summary>Bitfield of platforms this figure has been used on, in the 2011 (SSA-era) games.</summary>
    [ObservableProperty]
    public partial byte PlatformFlags2011 { get; set; }

    /// <summary>Bitfield of platforms this figure has been used on, in the 2013+ (SSF-era) games.</summary>
    [ObservableProperty]
    public partial byte PlatformFlags2013 { get; set; }

    /// <summary>The owner id stored by Spyro's Adventure and Giants (later games track ownership account-side).</summary>
    [ObservableProperty]
    public partial ulong OwnerId { get; set; }

    /// <summary>Whether the figure's Wow Pow (or Sensei Sky-Chi) upgrade has been purchased.</summary>
    [ObservableProperty]
    public partial bool WowPowPurchased { get; set; }

    /// <summary>Retained upgrades on the non-selected path (3-bit), kept when reposing/switching path.</summary>
    [ObservableProperty]
    public partial byte AlternatePathUpgrades { get; set; }

    /// <summary>Swap Force accolade rank (0-3).</summary>
    [ObservableProperty]
    public partial byte AccoladeRankSwapForce { get; set; }

    /// <summary>Giants accolade rank (0-3).</summary>
    [ObservableProperty]
    public partial byte AccoladeRankGiants { get; set; }

    /// <summary>The equipped trinket id (Swap Force onward).</summary>
    [ObservableProperty]
    public partial byte Trinket { get; set; }

    /// <summary>Packed Imaginators "battlegrounds" flags (Portal Master Level, ability slots/levels).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PortalMasterLevel), nameof(AbilitySlotCount))]
    public partial uint BattlegroundsFlags { get; set; }

    /// <summary>The Portal Master Level decoded from <see cref="BattlegroundsFlags"/>.</summary>
    public int PortalMasterLevel => (int)((BattlegroundsFlags >> 20) & 0x3F);

    /// <summary>The number of ability slots decoded from <see cref="BattlegroundsFlags"/>.</summary>
    public int AbilitySlotCount => (int)(((BattlegroundsFlags >> 18) & 0x03) + 1);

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
