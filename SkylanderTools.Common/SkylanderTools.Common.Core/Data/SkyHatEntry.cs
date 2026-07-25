using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data;

/// <summary>A catalog entry for a wearable hat.</summary>
public sealed partial class SkyHatEntry : ObservableObject, ISkyCatalogEntry
{
    /// <inheritdoc/>
    [ObservableProperty]
    public partial int? Id { get; set; }

    /// <inheritdoc/>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <inheritdoc/>
    [ObservableProperty]
    public partial SkylanderGame? Game { get; set; }

    /// <summary>Creates a copy of this entry.</summary>
    public SkyHatEntry Clone() => (SkyHatEntry)MemberwiseClone();

    object ICloneable.Clone() => Clone();
}
