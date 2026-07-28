using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a trap's `.sky` save file, holding the currently-trapped villain and
/// the cache of previously-trapped ones.</summary>
public sealed partial class TrapFile : SkyFile
{
    /// <summary>The number of cached (previously-trapped) villain slots on a trap.</summary>
    public const int CachedVillainCount = 5;

    /// <summary>Whether this trap ships with a pre-trapped variant villain (not required to load one).</summary>
    [ObservableProperty]
    public partial bool HasPreTrappedVillain { get; set; }

    /// <summary>The number of unique villains that have been captured in this trap.</summary>
    [ObservableProperty]
    public partial byte UniqueVillainsCaptured { get; set; }

    /// <summary>The villain id to load as this trap's variant.</summary>
    [ObservableProperty]
    public partial byte VariantVillainId { get; set; }

    /// <summary>The currently-trapped villain.</summary>
    public TrappedVillain ActiveVillain { get; private set; } = new();

    /// <summary>The cache of previously-trapped villains (most-recent first).</summary>
    public ObservableCollection<TrappedVillain> CachedVillains { get; private set; } =
        [.. Enumerable.Range(0, CachedVillainCount).Select(_ => new TrappedVillain())];

    internal TrapFile(byte[] rawData) : base(rawData) { }

    /// <inheritdoc/>
    public override SkyFile Clone()
    {
        var clone = (TrapFile)base.Clone();
        clone.ActiveVillain = ActiveVillain.Clone();
        clone.CachedVillains = [.. CachedVillains.Select(v => v.Clone())];
        return clone;
    }
}
