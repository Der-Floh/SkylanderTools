using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A physical character (identified by a shared <see cref="SkyObjectEntry.Id"/>) grouped with all of its catalog variants.</summary>
public sealed partial class SkyObject : ObservableObject
{
    /// <summary>Every catalog variant sharing this object's physical id.</summary>
    [ObservableProperty]
    public partial ObservableCollection<SkyObjectEntry> Variants { get; set; } = [];

    /// <summary>The variant currently selected for display/editing.</summary>
    [ObservableProperty]
    public partial SkyObjectEntry CurrentVariant { get; set; }

    /// <summary>Creates a group from at least one catalog variant, initially selecting the first.</summary>
    /// <param name="variants">The variants sharing this object's physical id. Must contain at least one entry.</param>
    public SkyObject(IEnumerable<SkyObjectEntry> variants)
    {
        if (variants is null)
            throw new ArgumentNullException(nameof(variants));

        Variants = new ObservableCollection<SkyObjectEntry>(variants);
        if (Variants.Count == 0)
            throw new ArgumentException("A SkyObject requires at least one variant.", nameof(variants));

        CurrentVariant = Variants[0];
    }

    /// <summary>Selects <paramref name="variant"/> as the <see cref="CurrentVariant"/>.</summary>
    /// <param name="variant">The variant to select. Should be one of <see cref="Variants"/>.</param>
    public void SelectVariant(SkyObjectEntry variant) => CurrentVariant = variant;

    /// <inheritdoc/>
    public override string ToString() => CurrentVariant.ToString();
}
