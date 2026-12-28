using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Extensions;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>All catalog data for one Skylanders game, as deserialized from a `games[]` entry in database.jsonc.</summary>
public sealed partial class SkyObjectGameData : ObservableObject
{
    /// <summary>The game this data belongs to.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial SkylanderGame Game { get; set; }

    /// <summary>This game's Skylander figures.</summary>
    [ObservableProperty]
    public partial ObservableCollection<SkylanderEntry> Skylanders { get; set; } = [];

    /// <summary>This game's collectible items.</summary>
    [ObservableProperty]
    public partial ObservableCollection<ItemEntry> Items { get; set; } = [];

    /// <summary>This game's vehicle figures.</summary>
    [ObservableProperty]
    public partial ObservableCollection<VehicleEntry> Vehicles { get; set; } = [];

    /// <summary>This game's traps.</summary>
    [ObservableProperty]
    public partial ObservableCollection<TrapEntry> Traps { get; set; } = [];

    /// <summary>This game's Imaginators Creation Crystals.</summary>
    [ObservableProperty]
    public partial ObservableCollection<CreationCrystalEntry> CreationCrystals { get; set; } = [];

    /// <summary>This game's wearable hats.</summary>
    [ObservableProperty]
    public partial ObservableCollection<SkyHatEntry> Hats { get; set; } = [];

    /// <summary>This game's selectable vehicle cosmetics (SuperChargers only; null otherwise).</summary>
    [JsonPropertyName("vehicleCosmetics")]
    [ObservableProperty]
    public partial VehicleCosmetics? VehicleCosmetics { get; set; }

    /// <summary>Selectable trinkets (Trap Team onward; empty otherwise).</summary>
    [JsonPropertyName("trinkets")]
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Trinkets { get; set; } = [];

    /// <summary>Selectable Imaginator battle classes (Imaginators only; empty otherwise).</summary>
    [JsonPropertyName("battleClasses")]
    [ObservableProperty]
    public partial ObservableCollection<BattleClassEntry> BattleClasses { get; set; } = [];

    /// <summary>The selectable parts of self-made Imaginators (Imaginators only; null otherwise).</summary>
    [ObservableProperty]
    public partial ImaginatorParts? ImaginatorParts { get; set; }

    /// <summary>This game's trappable villains (Trap Team only; empty otherwise).</summary>
    [JsonPropertyName("villains")]
    [ObservableProperty]
    public partial ObservableCollection<VillainEntry> Villains { get; set; } = [];

    /// <summary>This game's Heroic Challenges (Spyro's Adventure and Giants only; empty otherwise).</summary>
    [ObservableProperty]
    public partial ObservableCollection<HeroicChallengeEntry> HeroicChallenges { get; set; } = [];

    /// <summary>This game's quests (Giants and SWAP Force only; null otherwise).</summary>
    [ObservableProperty]
    public partial GameQuests? Quests { get; set; }

    /// <summary>The upgrades of the Skylanders that came with this game.</summary>
    [ObservableProperty]
    public partial ObservableCollection<SkylanderUpgrades> Upgrades { get; set; } = [];

    /// <summary>The Wow Pows of the Skylanders that this game brought back in a new pose.</summary>
    [ObservableProperty]
    public partial ObservableCollection<WowPowEntry> WowPows { get; set; } = [];

    /// <summary>Everything in this game that can be placed on the portal.</summary>
    [JsonIgnore]
    public IEnumerable<SkyObjectEntry> Entries => [.. Skylanders, .. Items, .. Vehicles, .. Traps, .. CreationCrystals];

    /// <inheritdoc/>
    public override string ToString() => Game.Title;
}
