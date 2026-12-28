using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A simple selectable catalog value - a stored id paired with a display name. Used for the
/// flat lookup lists in database.jsonc (vehicle cosmetics, trinkets, parts of Imaginators, …).</summary>
public sealed partial class NamedCatalogEntry : ObservableObject
{
    /// <summary>The value stored on the figure for this entry.</summary>
    [ObservableProperty]
    public partial int Id { get; set; }

    /// <summary>The entry's display name.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <inheritdoc/>
    public override string ToString() => DisplayName ?? $"#{Id}";
}
