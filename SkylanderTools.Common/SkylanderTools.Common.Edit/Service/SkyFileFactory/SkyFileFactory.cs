using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Common.Edit.Service.SkyFileFactory;

/// <inheritdoc/>
public sealed class SkyFileFactory : ISkyFileFactory
{
    private readonly ISkylanderRepository _repository;

    /// <summary>Creates a factory backed by the given catalog.</summary>
    /// <param name="repository">The catalog used to attach entry/group data to created files.</param>
    public SkyFileFactory(ISkylanderRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc/>
    public SkylanderFile CreateSkylander(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new SkylanderFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, _repository);
        return file;
    }

    /// <inheritdoc/>
    public VehicleFile CreateVehicle(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new VehicleFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, _repository);
        return file;
    }

    /// <inheritdoc/>
    public ItemFile CreateItem(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new ItemFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, _repository);
        return file;
    }

    /// <inheritdoc/>
    public TrapFile CreateTrap(ushort characterId, ushort variant)
    {
        var raw = CreateRawData(characterId, variant);
        var file = new TrapFile(raw) { CharacterId = characterId, Variant = variant };
        SkyFileDatabaseInfo.Attach(file, _repository);
        return file;
    }

    private static byte[] CreateRawData(ushort characterId, ushort variant)
        => SkyFileLayout.BuildBlankDump(characterId, variant);
}
