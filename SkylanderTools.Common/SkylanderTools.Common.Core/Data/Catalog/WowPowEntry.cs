using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The extra ability that a Skylander got when a game brought it back in a new pose.</summary>
public sealed partial class WowPowEntry : ObservableObject
{
    /// <summary>The ids of the Skylander.</summary>
    [ObservableProperty]
    public partial ObservableCollection<int> Ids { get; set; } = [];

    /// <summary>The only variant with the ability, or <see langword="null"/> if every new pose of the game has it.</summary>
    [ObservableProperty]
    public partial string? VariantId { get; set; }

    /// <summary>The name of the ability.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    /// <summary>What it does.</summary>
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    /// <inheritdoc/>
    public override string ToString() => DisplayName;
}
