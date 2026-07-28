using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Service.SkyFileFactory;

/// <summary>Creates blank, in-memory `.sky` files for a given character/variant.</summary>
public interface ISkyFileFactory
{
    /// <summary>Creates a blank Skylander file.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id.</param>
    SkylanderFile CreateSkylander(ushort characterId, ushort variant);

    /// <summary>Creates a blank vehicle file.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id.</param>
    VehicleFile CreateVehicle(ushort characterId, ushort variant);

    /// <summary>Creates a blank item file.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id.</param>
    ItemFile CreateItem(ushort characterId, ushort variant);

    /// <summary>Creates a blank trap file.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id.</param>
    TrapFile CreateTrap(ushort characterId, ushort variant);

    /// <summary>Creates a blank Creation Crystal (Imaginators) file.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id.</param>
    CreationCrystalFile CreateCreationCrystal(ushort characterId, ushort variant);
}
