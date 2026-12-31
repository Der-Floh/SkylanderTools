using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Service.SkyFileFactory;

/// <summary>Creates the in-memory `.sky` files of brand-new figures.</summary>
public interface ISkyFileFactory
{
    /// <summary>Creates a figure that no game has used yet. The catalog decides what kind of figure it is.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id.</param>
    /// <param name="serialNumber">What tells the figure apart from others of its kind, or <see langword="null"/> for the number that the first one gets.</param>
    SkyFile Create(ushort characterId, ushort variant, ushort? serialNumber = null);
}
