using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The upgrades of a Skylander: the basic ones, one of two paths, the Soul Gem, and for some figures an extra ability.</summary>
public sealed class UpgradeTreeViewModel : ObservableObject
{
    private readonly SkylanderFile _figure;
    private readonly IReadOnlyList<UpgradeGroupViewModel> _groups;
    private readonly int _purchasableCount;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names of the upgrades.</param>
    public UpgradeTreeViewModel(SkylanderFile figure, IFigureCatalogService catalog)
    {
        _figure = figure;
        var tree = catalog.GetUpgradeTree(figure.Entry);
        var pathBit = tree.Base.Count;
        var soulGemBit = pathBit + tree.PathA.Upgrades.Count;

        SkillPaths =
        [
            new("None", SkylanderSkillPath.None),
            new(tree.PathA.Name, SkylanderSkillPath.PathA),
            new(tree.PathB.Name, SkylanderSkillPath.PathB),
        ];
        Base = new("Basic", [.. tree.Base.Select((upgrade, bit) => CreateSlot(upgrade, bit, isConnected: bit > 0))]);
        PathA = CreatePath(tree.PathA, SkylanderSkillPath.PathA, pathBit);
        PathB = CreatePath(tree.PathB, SkylanderSkillPath.PathB, pathBit);
        Specials = [new("Soul Gem", [CreateSlot(tree.SoulGem, soulGemBit, isConnected: false)]), .. CreateExtraAbility("Sky-Chi", tree.SkyChi), .. CreateExtraAbility("Wow Pow", tree.WowPow)];

        _groups = [Base, PathA, PathB, .. Specials];
        _purchasableCount = _groups.Except([PathB]).Sum(group => group.Slots.Count);
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The selectable paths.</summary>
    public IReadOnlyList<Choice<SkylanderSkillPath>> SkillPaths { get; }

    /// <summary>The upgrades that don't depend on a path.</summary>
    public UpgradeGroupViewModel Base { get; }

    public UpgradeGroupViewModel PathA { get; }

    public UpgradeGroupViewModel PathB { get; }

    /// <summary>The Soul Gem, and the Wow Pow or Sky-Chi if the figure has one of them.</summary>
    public IReadOnlyList<UpgradeGroupViewModel> Specials { get; }

    /// <summary>The path the figure is on, or <see langword="null"/> if it holds a value that doesn't exist.</summary>
    public Choice<SkylanderSkillPath>? SelectedSkillPath
    {
        get => SkillPaths.FirstOrDefault(path => path.Value == _figure.SkillPath);
        set => _figure.SkillPath = value?.Value ?? _figure.SkillPath;
    }

    /// <summary>Whether the figure has chosen a path.</summary>
    public bool IsOnPath => PathA.IsActive || PathB.IsActive;

    /// <summary>How many of the figure's upgrades are bought, as text.</summary>
    public string Summary => $"{_groups.Sum(group => group.Slots.Count(slot => slot.IsUnlocked))} of {_purchasableCount} bought";

    private UpgradeSlotViewModel CreateSlot(UpgradeInfo upgrade, int bit, bool isConnected) => new(upgrade, isConnected, () => HasUpgrade(bit), () => ToggleUpgrade(bit));

    private UpgradeGroupViewModel CreatePath(UpgradePathInfo path, SkylanderSkillPath value, int firstBit) => new(
        path.Name,
        [.. path.Upgrades.Select((upgrade, index) => new UpgradeSlotViewModel(
            upgrade,
            isConnected: index > 0,
            () => IsPath(value) && HasUpgrade(firstBit + index),
            () => TogglePathUpgrade(value, firstBit + index)))],
        () => IsPath(value));

    private IEnumerable<UpgradeGroupViewModel> CreateExtraAbility(string title, UpgradeInfo? ability)
        => ability is null ? [] : [new(title, [new(ability, isConnected: true, () => _figure.WowPowPurchased, () => _figure.WowPowPurchased = !_figure.WowPowPurchased)])];

    // Both paths share the same bits, so an upgrade can only be bought on the path the figure is on.
    private void TogglePathUpgrade(SkylanderSkillPath path, int bit)
    {
        if (IsPath(path))
            ToggleUpgrade(bit);
        else
            _figure.SkillPath = path;
    }

    private bool IsPath(SkylanderSkillPath path) => _figure.SkillPath == path;

    private bool HasUpgrade(int bit) => (_figure.UpgradesPurchased & (1 << bit)) != 0;

    private void ToggleUpgrade(int bit) => _figure.UpgradesPurchased ^= (byte)(1 << bit);

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(SkylanderFile.UpgradesPurchased) or nameof(SkylanderFile.SkillPath) or nameof(SkylanderFile.WowPowPurchased)))
            return;

        foreach (var group in _groups)
            group.Refresh();
        OnPropertyChanged(nameof(SelectedSkillPath));
        OnPropertyChanged(nameof(IsOnPath));
        OnPropertyChanged(nameof(Summary));
    }
}
