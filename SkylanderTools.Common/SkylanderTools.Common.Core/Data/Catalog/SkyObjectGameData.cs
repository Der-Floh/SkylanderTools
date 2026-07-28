using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>All catalog data for one Skylanders game, as deserialized from a `games[]` entry in database.json.</summary>
public sealed partial class SkyObjectGameData : ObservableObject
{
    /// <summary>The game this data belongs to.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial SkylanderGame Game { get; set; }

    /// <summary>Whether returning figures in this game can unlock an extra Wow Pow ability.</summary>
    [ObservableProperty]
    public partial bool SupportsWowPow { get; set; }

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
    public partial ObservableCollection<NamedCatalogEntry> BattleClasses { get; set; } = [];

    /// <summary>This game's trappable villains (Trap Team only; empty otherwise).</summary>
    [JsonPropertyName("villains")]
    [ObservableProperty]
    public partial ObservableCollection<VillainEntry> Villains { get; set; } = [];

    /// <summary>
    /// This game's Heroic Challenges, keyed by challenge name with the completing Skylander's
    /// character id as the value. Empty for games without Heroic Challenges. Iteration order
    /// matters - it matches this game's contribution to the account-wide Heroic Challenges
    /// bitmask (see <see cref="SkylanderFile.HeroicChallenges"/>), so entries must stay
    /// in the same order as the real game's challenge numbering.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyDictionary<string, int> HeroicChallenges { get; set; } = new Dictionary<string, int>();

    /// <inheritdoc/>
    public override string ToString() => Game.DisplayName;
}
