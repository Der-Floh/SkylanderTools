using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>One of the two paths that a Skylander can take with its upgrades.</summary>
public sealed partial class UpgradePath : ObservableObject
{
    /// <summary>The name of the path.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    /// <summary>What its upgrades improve.</summary>
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    /// <summary>Its upgrades.</summary>
    [ObservableProperty]
    public partial ObservableCollection<UpgradeEntry> Upgrades { get; set; } = [];

    /// <inheritdoc/>
    public override string ToString() => DisplayName;
}
