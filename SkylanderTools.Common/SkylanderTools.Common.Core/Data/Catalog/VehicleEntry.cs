using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a vehicle figure.</summary>
public sealed partial class VehicleEntry : SkyObjectEntry
{
    /// <summary>The mods that fit on the vehicle, or <see langword="null"/> if it has none.</summary>
    [ObservableProperty]
    public partial VehicleMods? Mods { get; set; }

    /// <inheritdoc/>
    public override SkyObjectType Type => SkyObjectType.Vehicle;
}
