using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Format;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Common.Edit.Service.SkyFileFactory;

/// <inheritdoc cref="ISkyFileFactory"/>
/// <summary>Creates a factory that builds its files with the given serializer.</summary>
/// <param name="serializer">The serializer that turns a blank dump into a figure file.</param>
public sealed class SkyFileFactory(ISkyFileSerializer serializer) : ISkyFileFactory
{
    /// <inheritdoc/>
    public SkyFile Create(ushort characterId, ushort variant, ushort? serialNumber = null)
        => serializer.Deserialize(SkyFileHeader.BuildBlankDump(characterId, variant, serialNumber));
}
