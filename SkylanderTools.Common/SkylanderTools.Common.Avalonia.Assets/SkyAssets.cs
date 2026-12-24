using Avalonia.Platform;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Assets;

/// <summary>The shared "SkyAssets" figure-icon artwork used by every Avalonia app in the solution,
/// with helpers for building <c>avares://</c> paths into it.</summary>
public static class SkyAssets
{
    /// <summary>The avares base URI every SkyAssets file lives under.</summary>
    public const string BaseUri = "avares://SkylanderTools.Common.Avalonia.Assets/Assets/SkyAssets/";

    /// <summary>The avares path of the blank placeholder bitmap to show when a figure has no artwork.</summary>
    public const string FallbackIconUri = BaseUri + "_MiscIcons/BlankSymbol.png";

    /// <summary>The avares path of the blank placeholder SVG to show when a type/subtype has no icon yet.</summary>
    public const string FallbackSvgIconUri = BaseUri + "_MiscIcons/BlankSymbol.svg";

    /// <summary>The avares path of a catalog entry's figure icon, falling back to the blank placeholder if
    /// it has no artwork, or <see langword="null"/> if the entry has no id/variant to resolve one from.</summary>
    public static string? ResolveIconPath(SkyObjectEntry? entry)
    {
        if (entry?.Id is null || entry.VariantId is null)
            return null;

        var candidate = $"{BaseUri}{entry.Type}/{entry.Id}_{entry.VariantId}.png";
        return AssetLoader.Exists(new Uri(candidate)) ? candidate : FallbackIconUri;
    }

    /// <summary>The avares path of an element's symbol icon.</summary>
    public static string ResolveElementIconPath(SkylanderElement element)
        => $"{BaseUri}_Elements/{element.ToString().ToLowerInvariant()}.svg";

    /// <summary>The avares path of a figure type's symbol SVG, falling back to the blank placeholder
    /// SVG if no icon has been added for it yet.</summary>
    public static string ResolveTypeIconPath(SkyObjectType type)
        => ResolveSvgIcon($"_Types/{type}");

    /// <summary>The avares path of a subtype's symbol SVG, falling back to the blank placeholder SVG
    /// if no icon has been added for it yet.</summary>
    public static string ResolveSubTypeIconPath(string subTypeTag)
        => ResolveSvgIcon($"_SubTypes/{subTypeTag}");

    // _Types/_SubTypes icons are all SVGs, added incrementally - use whichever is present, falling
    // back to the blank placeholder SVG if it hasn't been added yet.
    private static string ResolveSvgIcon(string baseNameNoExtension)
    {
        var candidate = $"{BaseUri}{baseNameNoExtension}.svg";
        return AssetLoader.Exists(new Uri(candidate)) ? candidate : FallbackSvgIconUri;
    }
}
