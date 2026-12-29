using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The upgrades of a Skylander. Figures store the base upgrades first, then those of the path they are on, and then
/// the Soul Gem.</summary>
public sealed partial class SkylanderUpgrades : ObservableObject
{
    /// <summary>The ids of the Skylander.</summary>
    [ObservableProperty]
    public partial ObservableCollection<int> Ids { get; set; } = [];

    /// <summary>The upgrades that don't depend on a path.</summary>
    [ObservableProperty]
    public partial ObservableCollection<UpgradeEntry> Base { get; set; } = [];

    /// <summary>The first path.</summary>
    [ObservableProperty]
    public partial UpgradePath PathA { get; set; } = new();

    /// <summary>The second path, which has as many upgrades as the first one.</summary>
    [ObservableProperty]
    public partial UpgradePath PathB { get; set; } = new();

    /// <summary>The upgrade that comes with the Soul Gem.</summary>
    [ObservableProperty]
    public partial UpgradeEntry SoulGem { get; set; } = new();

    /// <summary>The Sky-Chi of a Sensei, or <see langword="null"/> for other Skylanders.</summary>
    [ObservableProperty]
    public partial UpgradeEntry? SkyChi { get; set; }
}
