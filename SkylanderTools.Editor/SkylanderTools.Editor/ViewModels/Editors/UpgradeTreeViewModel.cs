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

        Base = new("Basic", [.. tree.Base.Select((upgrade, bit) => CreateSlot(upgrade, bit, isConnected: bit > 0))]);
        PathA = CreatePath(tree.PathA, SkylanderSkillPath.PathA, firstPathBit);
        PathB = CreatePath(tree.PathB, SkylanderSkillPath.PathB, firstPathBit);
        Specials = [new("Soul Gem", [CreateSlot(tree.SoulGem, soulGemBit, isConnected: false)]), .. CreateExtraAbility("Sky-Chi", tree.SkyChi), .. CreateExtraAbility("Wow Pow", tree.WowPow)];

        _groups = [Base, PathA, PathB, .. Specials];
        _purchasableCount = _groups.Except([PathB]).Sum(group => group.Slots.Count);
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The upgrades that don't depend on a path.</summary>
    public UpgradeGroupViewModel Base { get; }

    public UpgradeGroupViewModel PathA { get; }

    public UpgradeGroupViewModel PathB { get; }

    /// <summary>The Soul Gem, and the Wow Pow or Sky-Chi if the figure has one of them.</summary>
    public IReadOnlyList<UpgradeGroupViewModel> Specials { get; }

    /// <summary>Whether the figure is on a path.</summary>
    public bool IsOnPath => PathA.IsActive || PathB.IsActive;

    /// <summary>How many of the figure's upgrades are bought, as text.</summary>
    public string Summary => $"{_groups.Sum(group => group.Slots.Count(slot => slot.IsUnlocked))} of {_purchasableCount} bought";

    private UpgradeSlotViewModel CreateSlot(UpgradeInfo upgrade, int bit, bool isConnected) => new(upgrade, isConnected, () => HasUpgrade(bit), () => _figure.UpgradesPurchased ^= (byte)(1 << bit));

    private UpgradeGroupViewModel CreatePath(UpgradePathInfo path, SkylanderSkillPath value, int firstBit) => new(
        path.Name,
        [.. path.Upgrades.Select((upgrade, index) => new UpgradeSlotViewModel(
            upgrade,
            isConnected: index > 0,
            () => IsPath(value) && HasUpgrade(firstBit + index),
            () => TogglePathUpgrade(value, 1 << (firstBit + index))))],
        path.Description,
        () => IsPath(value));

    private IEnumerable<UpgradeGroupViewModel> CreateExtraAbility(string title, UpgradeInfo? ability)
        => ability is null ? [] : [new(title, [new(ability, isConnected: true, () => _figure.WowPowPurchased, () => _figure.WowPowPurchased = !_figure.WowPowPurchased)])];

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
        OnPropertyChanged(nameof(IsOnPath));
        OnPropertyChanged(nameof(Summary));
    }
}
