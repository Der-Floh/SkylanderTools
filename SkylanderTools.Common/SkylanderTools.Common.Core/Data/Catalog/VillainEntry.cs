using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A Trap Team trappable villain. The on-tag villain-type byte <see cref="Id"/> is not yet known
/// for every villain, so it may be null until the id table is filled in.</summary>
public sealed partial class VillainEntry : ObservableObject
{
    /// <summary>The villain-type byte stored on a trap, or <see langword="null"/> if not yet known.</summary>
    [ObservableProperty]
    public partial int? Id { get; set; }

    /// <summary>The villain's display name.</summary>
    [JsonPropertyName("displayName")]
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <summary>The villain's element, or <see langword="null"/> for elementless villains (e.g. Kaos).</summary>
    [ObservableProperty]
    public partial SkylanderElement? Element { get; set; }

    /// <summary>Named special variants beyond the base/evolved forms (e.g. "Outlaw", "Red Hot").</summary>
    [ObservableProperty]
    public partial ObservableCollection<string> Variants { get; set; } = [];

    /// <inheritdoc/>
    public override string ToString() => DisplayName ?? $"#{Id}";
}
