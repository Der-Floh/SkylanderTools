using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The mods that fit on a vehicle. A figure stores the place that a mod has in its list, starting with 0. The mods
/// that a new vehicle comes with are the first ones, and those that its own SuperCharger unlocks are the last ones.</summary>
public sealed partial class VehicleMods : ObservableObject
{
    /// <summary>The performance mods.</summary>
    [ObservableProperty]
    public partial ObservableCollection<string> Performance { get; set; } = [];

    /// <summary>The specialty mods.</summary>
    [ObservableProperty]
    public partial ObservableCollection<string> Specialty { get; set; } = [];

    /// <summary>The horns.</summary>
    [ObservableProperty]
    public partial ObservableCollection<string> Horn { get; set; } = [];
}
