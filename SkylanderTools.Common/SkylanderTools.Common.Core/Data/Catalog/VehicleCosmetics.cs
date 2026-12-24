using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The catalog of selectable vehicle cosmetics for SuperChargers, grouped by cosmetic type, as
/// deserialized from the <c>vehicleCosmetics</c> key in database.jsonc.</summary>
public sealed partial class VehicleCosmetics : ObservableObject
{
    /// <summary>Available vehicle decorations.</summary>
    [JsonPropertyName("decoration")]
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Decoration { get; set; } = [];

    /// <summary>Available vehicle toppers.</summary>
    [JsonPropertyName("topper")]
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Topper { get; set; } = [];

    /// <summary>Available vehicle neons.</summary>
    [JsonPropertyName("neon")]
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Neon { get; set; } = [];

    /// <summary>Available vehicle shouts.</summary>
    [JsonPropertyName("shout")]
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Shout { get; set; } = [];
}
