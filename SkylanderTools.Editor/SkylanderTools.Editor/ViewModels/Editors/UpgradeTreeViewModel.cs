using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The upgrades of a Skylander: the basic ones, one of two paths, the Soul Gem, and for some figures an extra ability.</summary>
public sealed class UpgradeTreeViewModel : ObservableObject
{
    private readonly SkylanderFile _figure;
    private readonly IReadOnlyList<UpgradeGroupViewModel> _groups;
    private readonly int _pathBits;
    private readonly int _purchasableCount;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the upgrades.</param>
    public UpgradeTreeViewModel(SkylanderFile figure, IFigureCatalogService catalog)
    {
        _figure = figure;
        var tree = catalog.GetUpgradeTree(figure.Entry);
        var firstPathBit = tree.Base.Count;
        var soulGemBit = firstPathBit + tree.PathA.Upgrades.Count;
        _pathBits = (1 << soulGemBit) - (1 << firstPathBit);

        Base = new("Basic", [.. tree.Base.Select(CreateSlot)]);
        PathA = CreatePath(tree.PathA, SkylanderSkillPath.PathA, firstPathBit);
        PathB = CreatePath(tree.PathB, SkylanderSkillPath.PathB, firstPathBit);
        SoulGem = new("Soul Gem", [CreateSlot(tree.SoulGem, soulGemBit)]);
        ExtraAbility = tree switch
        {
            { SkyChi: { } skyChi } => CreateExtraAbility("Sky-Chi", skyChi),
            { WowPow: { } wowPow } => CreateExtraAbility("Wow Pow", wowPow),
            _ => new(string.Empty, []),
        };

        _groups = [Base, PathA, PathB, SoulGem, ExtraAbility];
        _purchasableCount = _groups.Except([PathB]).Sum(group => group.Slots.Count);
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The upgrades that don't depend on a path.</summary>
    public UpgradeGroupViewModel Base { get; }

    public UpgradeGroupViewModel PathA { get; }

    public UpgradeGroupViewModel PathB { get; }

    public UpgradeGroupViewModel SoulGem { get; }

    /// <summary>The Wow Pow or Sky-Chi, or nothing if the figure has none of them.</summary>
    public UpgradeGroupViewModel ExtraAbility { get; }

    /// <summary>How many of the figure's upgrades are bought, as text.</summary>
    public string Summary => Summarize([this]);

    private int BoughtCount => _groups.Sum(group => group.Slots.Count(slot => slot.IsUnlocked));

    /// <summary>Tells how many upgrades of several trees are bought.</summary>
    public static string Summarize(IEnumerable<UpgradeTreeViewModel> trees)
    {
        var (bought, total) = trees.Aggregate((Bought: 0, Total: 0), (sum, tree) => (sum.Bought + tree.BoughtCount, sum.Total + tree._purchasableCount));
        return $"{bought} of {total} bought";
    }

    private UpgradeSlotViewModel CreateSlot(UpgradeInfo upgrade, int bit) => new(upgrade, () => HasUpgrade(bit), () => _figure.UpgradesPurchased ^= (byte)(1 << bit));

    private UpgradeGroupViewModel CreatePath(UpgradePathInfo path, SkylanderSkillPath value, int firstBit) => new(
        path.Name,
        [.. path.Upgrades.Select((upgrade, index) => new UpgradeSlotViewModel(
            upgrade,
            () => IsPath(value) && HasUpgrade(firstBit + index),
            () => TogglePathUpgrade(value, 1 << (firstBit + index))))],
        path.Description,
        () => IsPath(value));

    private UpgradeGroupViewModel CreateExtraAbility(string title, UpgradeInfo ability)
        => new(title, [new(ability, () => _figure.WowPowPurchased, () => _figure.WowPowPurchased = !_figure.WowPowPurchased)]);

    // A figure is only on the path that it has upgrades of. Both paths share the same bits, so its upgrades come along when it changes the path.
    private void TogglePathUpgrade(SkylanderSkillPath path, int upgrade)
    {
        var upgrades = IsPath(path) ? _figure.UpgradesPurchased ^ upgrade : _figure.UpgradesPurchased | upgrade;
        _figure.SkillPath = (upgrades & _pathBits) == 0 ? SkylanderSkillPath.None : path;
        _figure.UpgradesPurchased = (byte)upgrades;
    }

    private bool IsPath(SkylanderSkillPath path) => _figure.SkillPath == path;

    private bool HasUpgrade(int bit) => (_figure.UpgradesPurchased & (1 << bit)) != 0;

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(SkylanderFile.UpgradesPurchased) or nameof(SkylanderFile.SkillPath) or nameof(SkylanderFile.WowPowPurchased)))
            return;

        foreach (var group in _groups)
            group.Refresh();
        OnPropertyChanged(nameof(Summary));
    }
}
