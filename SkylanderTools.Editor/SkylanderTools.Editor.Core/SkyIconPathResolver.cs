using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Editor.Core;

/// <summary>
/// Builds the path of a figure's icon asset relative to the shared "SkyAssets" folder (e.g. "Skylander/0_0x0000.png")
/// </summary>
public static class SkyIconPathResolver
{
    /// <summary>Returns the SkyAssets-relative icon path for <paramref name="entry"/>, or
    /// <see langword="null"/> if it lacks an id/variant.</summary>
    public static string? ResolveRelativePath(SkyObjectEntry? entry)
        => entry?.Id is null || entry.VariantId is null
            ? null
            : $"{entry.Type}/{entry.Id}_{entry.VariantId}.png";
}
