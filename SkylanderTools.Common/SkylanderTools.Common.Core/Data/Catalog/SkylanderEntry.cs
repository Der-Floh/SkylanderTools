using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a Skylander figure.</summary>
public sealed partial class SkylanderEntry : SkyObjectEntry
{
    private const ushort ReposedFlag = 0x0800;

    /// <summary>The figure's category, where it differs from a standard Skylander.</summary>
    [ObservableProperty]
    public partial SkylanderSubType? SubType { get; set; }

    /// <summary>Whether this is a Skylander of an earlier game in a new pose.</summary>
    [JsonIgnore]
    public bool IsReposed => (VariantNumber & ReposedFlag) is ReposedFlag;

    /// <inheritdoc/>
    public override SkyObjectType Type => SkyObjectType.Skylander;

    /// <inheritdoc/>
    public override string? SubTypeTag => SubType?.ToString();
}
