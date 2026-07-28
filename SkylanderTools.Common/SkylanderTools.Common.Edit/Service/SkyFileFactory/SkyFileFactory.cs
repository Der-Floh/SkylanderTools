using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Common.Edit.Service.SkyFileFactory;

/// <inheritdoc/>
/// <summary>Creates a factory backed by the given catalog.</summary>
/// <param name="repository">The catalog used to attach entry/group data to created files.</param>
public sealed class SkyFileFactory(ISkylanderRepository repository) : ISkyFileFactory
{

    /// <inheritdoc/>
    public SkylanderFile CreateSkylander(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new SkylanderFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, repository);
        return file;
    }

    /// <inheritdoc/>
    public VehicleFile CreateVehicle(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new VehicleFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, repository);
        return file;
    }

    /// <inheritdoc/>
    public ItemFile CreateItem(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new ItemFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, repository);
        return file;
    }

    /// <inheritdoc/>
    public TrapFile CreateTrap(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new TrapFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, repository);
        return file;
    }

    /// <inheritdoc/>
    public CreationCrystalFile CreateCreationCrystal(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new CreationCrystalFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, repository);
        return file;
    }

    private static byte[] CreateRawData(ushort characterId, ushort variant)
        => SkyFileLayout.BuildBlankDump(characterId, variant);
}
