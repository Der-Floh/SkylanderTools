using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a Skylander figure.</summary>
public sealed partial class SkylanderEntry : SkyObjectEntry
{
    /// <summary>The figure's category, where it differs from a standard Skylander.</summary>
    [ObservableProperty]
    public partial SkylanderSubType? SubType { get; set; }

    /// <inheritdoc/>
    public override SkyObjectType Type => SkyObjectType.Skylander;

    /// <inheritdoc/>
    public override string? SubTypeTag => SubType?.ToString();
}
