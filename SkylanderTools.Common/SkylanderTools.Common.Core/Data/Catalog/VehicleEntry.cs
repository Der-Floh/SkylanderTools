namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a vehicle figure.</summary>
public sealed class VehicleEntry : SkyObjectEntry
{
    /// <inheritdoc/>
    public override SkyObjectType Type => SkyObjectType.Vehicle;
}
