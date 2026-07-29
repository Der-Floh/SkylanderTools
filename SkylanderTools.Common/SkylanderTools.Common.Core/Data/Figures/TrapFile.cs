using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a trap's `.sky` save file, holding the currently-trapped villain and
/// the cache of previously-trapped ones.</summary>
public sealed partial class TrapFile : SkyFile
{
    /// <summary>The number of cached (previously-trapped) villain slots on a trap.</summary>
    public const int CachedVillainCount = 5;

    /// <summary>Whether this trap ships with a pre-trapped villain. Derived from <see cref="VariantVillainId"/>:
    /// a trap has a pre-trapped villain exactly when it has a default villain.</summary>
    public bool HasPreTrappedVillain => VariantVillainId != 0;

    /// <summary>The number of unique villains that have been captured in this trap.</summary>
    [ObservableProperty]
    public partial byte UniqueVillainsCaptured { get; set; }

    /// <summary>The default ("variant") villain this trap loads when its active slot is empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreTrappedVillain))]
    public partial byte VariantVillainId { get; set; }

    /// <summary>The currently-trapped villain.</summary>
    public TrappedVillain ActiveVillain { get; private set; } = new();

    /// <summary>The cache of previously-trapped villains (most-recent first).</summary>
    public ObservableCollection<TrappedVillain> CachedVillains { get; private set; } =
        [.. Enumerable.Range(0, CachedVillainCount).Select(_ => new TrappedVillain())];

    internal TrapFile(byte[] rawData) : base(rawData) { }

    /// <summary>Applies the game's villain-swap behaviour: the just-replaced villain is pushed onto the
    /// front of the cache (shifting the rest down and dropping the oldest), and the unique-capture count
    /// grows when the now-current villain has never been in this trap before.</summary>
    /// <param name="previousActive">The villain that occupied the active slot before it was replaced.</param>
    public void ApplyVillainSwap(TrappedVillain previousActive)
    {
        if (previousActive is null)
            throw new ArgumentNullException(nameof(previousActive));

        var seenBefore = new HashSet<byte>(CachedVillains
            .Select(v => v.VillainId)
            .Append(previousActive.VillainId)
            .Where(id => id != 0));

        if (previousActive.VillainId != 0)
        {
            for (var i = CachedVillainCount - 1; i > 0; i--)
                CachedVillains[i].CopyFrom(CachedVillains[i - 1]);
            CachedVillains[0].CopyFrom(previousActive);
        }

        var newId = ActiveVillain.VillainId;
        if (newId != 0 && !seenBefore.Contains(newId) && UniqueVillainsCaptured < byte.MaxValue)
            UniqueVillainsCaptured++;
    }

    /// <inheritdoc/>
    public override SkyFile Clone()
    {
        var clone = (TrapFile)base.Clone();
        clone.ActiveVillain = ActiveVillain.Clone();
        clone.CachedVillains = [.. CachedVillains.Select(v => v.Clone())];
        return clone;
    }
}
