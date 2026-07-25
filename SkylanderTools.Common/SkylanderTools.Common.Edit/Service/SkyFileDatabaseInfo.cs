using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Common.Edit.Service;

/// <summary>Attaches catalog data (<see cref="SkyFile.Entry"/>/<see cref="SkyFile.Group"/>) to a deserialized file.</summary>
internal static class SkyFileDatabaseInfo
{
    /// <summary>Looks up and attaches this file's catalog entry and variant group.</summary>
    /// <param name="file">The file to attach catalog data to.</param>
    /// <param name="repository">The catalog to look up entries in.</param>
    /// <remarks>
    /// Prefers the exact (characterId, variant) match; falls back to the characterId-only lookup
    /// for catalog entries whose variantId data is missing/incomplete.
    /// </remarks>
    public static void Attach(SkyFile file, ISkylanderRepository repository)
    {
        file.Entry = repository.FindEntry(file.CharacterId, file.Variant)
            ?? repository.FindEntry(file.CharacterId);
        file.Group = repository.FindGroup(file.CharacterId);
    }
}
