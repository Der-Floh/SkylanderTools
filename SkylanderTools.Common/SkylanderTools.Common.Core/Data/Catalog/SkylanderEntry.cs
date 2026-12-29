using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a Skylander figure.</summary>
public sealed partial class SkylanderEntry : SkyObjectEntry
{
    private const ushort ReposedFlag = 0x0800;
    private const int FirstTopId = 2000;

    /// <summary>The figure's category, where it differs from a standard Skylander.</summary>
    [ObservableProperty]
    public partial SkylanderSubType? SubType { get; set; }

    /// <summary>What the figure can do in a SWAP Zone, for the bottom halves of SWAP Force figures.</summary>
    [ObservableProperty]
    public partial SwapSkill? SwapSkill { get; set; }

    /// <summary>Which half of a SWAP Force figure this is, or <see langword="null"/> for all other figures.</summary>
    [JsonIgnore]
    public SwapForceHalf? Half => SubType is not SkylanderSubType.Swappable ? null : Id >= FirstTopId ? SwapForceHalf.Top : SwapForceHalf.Bottom;

    /// <summary>The name of the figure that a half belongs to, for example "Dark Blast Zone".</summary>
    [JsonIgnore]
    public string? WholeName => RemoveSuffix(DisplayName);

    /// <summary>The name of the character that a half belongs to, for example "Blast Zone".</summary>
    [JsonIgnore]
    public string? WholeBaseName => RemoveSuffix(BaseName);

    /// <summary>Whether this is a Skylander of an earlier game in a new pose.</summary>
    [JsonIgnore]
    public bool IsReposed => (VariantNumber & ReposedFlag) is ReposedFlag;

    /// <inheritdoc/>
    public override SkyObjectType Type => SkyObjectType.Skylander;

    /// <inheritdoc/>
    public override string? SubTypeTag => SubType?.ToString();

    /// <inheritdoc/>
    protected override string? NameSuffix => Half is { } half ? $" ({half})" : null;

    private string? RemoveSuffix(string? name) => NameSuffix is { } suffix ? name?.Replace(suffix, string.Empty) : name;
}
