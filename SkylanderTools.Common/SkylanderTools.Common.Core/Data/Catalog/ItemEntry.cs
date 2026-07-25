using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a collectible item.</summary>
public sealed partial class ItemEntry : SkyObjectEntry
{
    /// <summary>The item's category.</summary>
    [ObservableProperty]
    public partial ItemSubType? SubType { get; set; }

    /// <inheritdoc/>
    public override SkyObjectType Type => SkyObjectType.Item;

    /// <inheritdoc/>
    public override string? SubTypeTag => SubType?.ToString();
}
