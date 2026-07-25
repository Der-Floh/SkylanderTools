using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A catalog entry for a villain-capturing trap.</summary>
public sealed partial class TrapEntry : SkyObjectEntry
{
    /// <summary>The trap's category.</summary>
    [ObservableProperty]
    public partial TrapSubType? SubType { get; set; }

    /// <inheritdoc/>
    public override SkyObjectType Type => SkyObjectType.Trap;

    /// <inheritdoc/>
    public override string? SubTypeTag => SubType?.ToString();
}
