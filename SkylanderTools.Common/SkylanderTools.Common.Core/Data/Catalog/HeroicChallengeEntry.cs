using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a Heroic Challenge.</summary>
public sealed partial class HeroicChallengeEntry : ObservableObject
{
    /// <summary>The character id of the Skylander that unlocks this challenge.</summary>
    [ObservableProperty]
    public partial int Id { get; set; }

    /// <summary>The challenge's bit position in <see cref="SkylanderFile.HeroicChallenges"/>.</summary>
    [ObservableProperty]
    public partial int Bit { get; set; }

    /// <summary>The challenge's display name.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <inheritdoc/>
    public override string ToString() => DisplayName ?? $"#{Id}";
}
