using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>Base catalog entry for any physical object (Skylander, item, vehicle, or trap) that can be placed on the portal.</summary>
public abstract partial class SkyObjectEntry : ObservableObject, ISkyCatalogEntry
{
    private const string SkyFileExtension = ".sky";

    /// <summary>The entry's elemental affinity, if it has one.</summary>
    [ObservableProperty]
    public partial SkylanderElement? Element { get; set; }

    /// <inheritdoc/>
    [ObservableProperty]
    public partial SkylanderGame? Game { get; set; }

    /// <inheritdoc/>
    [ObservableProperty]
    public partial int? Id { get; set; }

    /// <summary>The hex-encoded variant id distinguishing this repaint/variant from others sharing the same <see cref="Id"/>.</summary>
    [ObservableProperty]
    public partial string? VariantId { get; set; }

    /// <summary>The stable name identifying this character across every game it appears in, regardless of variant.</summary>
    [ObservableProperty]
    public partial string? BaseName { get; set; }

    /// <inheritdoc/>
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <summary>The variant tags applied to this entry (e.g. "Legendary", "Series 2"), in outer-to-inner order.</summary>
    [ObservableProperty]
    public partial ObservableCollection<string> Variants { get; set; } = [];

    /// <summary>How this entry exists in the real world (physical figure, prototype, digital-only, or placeholder). Defaults to <see cref="SkyExistence.Normal"/>.</summary>
    [ObservableProperty]
    public partial SkyExistence Existence { get; set; } = SkyExistence.Normal;

    /// <summary>The variant id whose artwork shows this entry. Differs from <see cref="VariantId"/> only for
    /// <see cref="SkyExistence.Physical"/> figures, which look like their normal counterpart in-game.</summary>
    public string? IconVariantId { get => field ?? VariantId; internal set; }

    /// <summary>The file name of this entry's artwork, or <see langword="null"/> if it lacks an id/variant.</summary>
    public string? IconFileName => Id is null || VariantId is null ? null : $"{Id}_{IconVariantId}.png";

    /// <summary>The broad object category this entry belongs to.</summary>
    public abstract SkyObjectType Type { get; }

    /// <summary>A subtype tag used to build <see cref="SkyFilePath"/>, or <see langword="null"/> if this entry has none.</summary>
    public virtual string? SubTypeTag => null;

    /// <summary>The `.sky` file name for this entry, built from <see cref="BaseName"/> and <see cref="Variants"/>.</summary>
    public string FileName => BuildFileName();

    /// <summary>The relative path (type/subtype/element/file name) this entry's save file is stored under.</summary>
    public string SkyFilePath => Path.Combine(
        Type.ToString(),
        SubTypeTag ?? "None",
        Element?.ToString() ?? "None",
        FileName);

    // " (Top)"/" (Bottom)" marks a SWAP Force half - keep it after the variant tags, not folded in.
    private string BuildFileName()
    {
        if (string.IsNullOrWhiteSpace(BaseName))
            throw new InvalidOperationException("BaseName cannot be empty.");

        if (Variants.Count == 0)
            return BaseName + SkyFileExtension;

        const string bottom = " (Bottom)";
        const string top = " (Top)";
        var structuralSuffix =
            BaseName!.EndsWith(bottom, StringComparison.Ordinal) ? bottom :
            BaseName.EndsWith(top, StringComparison.Ordinal) ? top : "";

        var fileBase = structuralSuffix.Length > 0
            ? BaseName[..^structuralSuffix.Length]
            : BaseName;
        var varPart = string.Join(" ", Variants.AsEnumerable().Reverse().Select(v => $"({v})"));

        return fileBase + " " + varPart + structuralSuffix + SkyFileExtension;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        var tag = Element?.ToString() ?? SubTypeTag ?? Type.ToString();
        return $"{DisplayName} ({tag})";
    }

    /// <summary>Creates a copy of this entry, independent of the original's <see cref="Variants"/> collection.</summary>
    /// <remarks>
    /// Uses <see cref="object.MemberwiseClone"/>, which shares reference-type fields by default —
    /// <see cref="Variants"/> is deep-copied here because it's the only owned, mutable
    /// reference-type field on this hierarchy today. A future property that adds another one
    /// needs the same treatment.
    /// </remarks>
    public virtual SkyObjectEntry Clone()
    {
        var clone = (SkyObjectEntry)MemberwiseClone();
        clone.Variants = [.. Variants];
        return clone;
    }

    object ICloneable.Clone() => Clone();
}
