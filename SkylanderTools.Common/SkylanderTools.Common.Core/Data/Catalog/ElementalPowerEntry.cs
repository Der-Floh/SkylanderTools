using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>An Elemental Power of Imaginators.</summary>
public sealed partial class ElementalPowerEntry : ObservableObject
{
    /// <summary>The value stored on the figure for this power.</summary>
    [ObservableProperty]
    public partial int Id { get; set; }

    /// <summary>The name of the power.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <summary>The element that an Imaginator needs for this power.</summary>
    [ObservableProperty]
    public partial SkylanderElement Element { get; set; }

    /// <inheritdoc/>
    public override string ToString() => DisplayName ?? $"#{Id}";
}
