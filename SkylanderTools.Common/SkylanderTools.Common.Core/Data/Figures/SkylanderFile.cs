using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a Skylander figure's `.sky` save file.</summary>
public sealed partial class SkylanderFile : SkyFile
{
    /// <summary>The most characters a nickname can have.</summary>
    public const int MaxNicknameLength = 16;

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

    /// <summary>Bitmask of purchased upgrades, starting with the lowest bit: the four base upgrades, the three of
    /// the selected path, and the Soul Gem. The halves of SWAP Force figures have only three base upgrades and two
    /// on a path.</summary>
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
    [ObservableProperty]
    public partial ulong HeroicChallenges { get; set; }

    /// <summary>When this figure was first played, if known.</summary>
    [ObservableProperty]
    public partial DateTime? FirstPlayed { get; set; }

    /// <summary>When this figure was last played, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastPlayed { get; set; }

    /// <summary>Giants "Monster Masher" quest progress, out of 1000. Also the number of enemies defeated.</summary>
    [ObservableProperty]
    public partial ushort MonsterMasherProgress { get; set; }

    /// <summary>Giants "Battle Champ" quest progress, out of 10.</summary>
    [ObservableProperty]
    public partial byte BattleChampProgress { get; set; }

    /// <summary>Giants "Chow Hound" quest progress, out of 50.</summary>
    [ObservableProperty]
    public partial byte ChowHoundProgress { get; set; }

    /// <summary>Whether the Giants "Heroic Challenger" quest has been completed.</summary>
    [ObservableProperty]
    public partial bool HeroicChallengerComplete { get; set; }

    /// <summary>Whether the Giants "Arena Artist" quest has been completed.</summary>
    [ObservableProperty]
    public partial bool ArenaArtistComplete { get; set; }

    /// <summary>Giants "Elementalist" quest progress, out of 7500.</summary>
    [ObservableProperty]
    public partial ushort ElementalistProgress { get; set; }

    /// <summary>Progress of the first Giants quest that depends on the element.</summary>
    [ObservableProperty]
    public partial ushort GiantsElementalQuest1Progress { get; set; }

    /// <summary>Progress of the second Giants quest that depends on the element.</summary>
    [ObservableProperty]
    public partial ushort GiantsElementalQuest2Progress { get; set; }

    /// <summary>Progress of the Giants quest that only this Skylander has.</summary>
    [ObservableProperty]
    public partial ushort GiantsOwnQuestProgress { get; set; }

    /// <summary>SWAP Force "Badguy Basher" quest progress, out of 1000.</summary>
    [ObservableProperty]
    public partial ushort BadguyBasherProgress { get; set; }

    /// <summary>SWAP Force "Fruit Frontiersman" quest progress, out of 15.</summary>
    [ObservableProperty]
    public partial byte FruitFrontiersmanProgress { get; set; }

    /// <summary>Whether the SWAP Force "Flawless Challenger" quest has been completed.</summary>
    [ObservableProperty]
    public partial bool FlawlessChallengerComplete { get; set; }

    /// <summary>SWAP Force "True Gladiator" quest progress, out of 10.</summary>
    [ObservableProperty]
    public partial byte TrueGladiatorProgress { get; set; }

    /// <summary>Whether the SWAP Force "Totally Maxed Out" quest has been completed.</summary>
    [ObservableProperty]
    public partial bool TotallyMaxedOutComplete { get; set; }

    /// <summary>SWAP Force "Elementalist" quest progress, out of 7500.</summary>
    [ObservableProperty]
    public partial ushort SwapForceElementalistProgress { get; set; }

    /// <summary>Progress of the first SWAP Force quest that depends on the element.</summary>
    [ObservableProperty]
    public partial ushort SwapForceElementalQuest1Progress { get; set; }

    /// <summary>Progress of the second SWAP Force quest that depends on the element.</summary>
    [ObservableProperty]
    public partial ushort SwapForceElementalQuest2Progress { get; set; }

    /// <summary>Progress of the SWAP Force quest that only this Skylander has.</summary>
    [ObservableProperty]
    public partial ushort SwapForceOwnQuestProgress { get; set; }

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

    /// <summary>The number of upgrades that are set in <see cref="UpgradesPurchased"/>.</summary>
    public int UpgradesPurchasedCount => BitCounter.Count(UpgradesPurchased);

    /// <summary>The level corresponding to <see cref="Experience"/>.</summary>
    public int Level => SkylanderLevels.GetLevel(Experience, GiantsExperienceCap);

    /// <summary>The most experience that Giants stores on this figure, which moves its higher levels.</summary>
    public uint GiantsExperienceCap => SkylanderLevels.GetGiantsExperienceCap(Variant);

    internal SkylanderFile(byte[] rawData) : base(rawData) { }
}
