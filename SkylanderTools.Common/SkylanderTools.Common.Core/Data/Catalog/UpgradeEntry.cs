using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>An upgrade of a Skylander.</summary>
public sealed partial class UpgradeEntry : ObservableObject
{
    /// <summary>The name of the upgrade.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    /// <summary>What it does. The buttons have the names that the games give them on every console, such as "Attack 1".</summary>
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    /// <inheritdoc/>
    public override string ToString() => DisplayName;
}
