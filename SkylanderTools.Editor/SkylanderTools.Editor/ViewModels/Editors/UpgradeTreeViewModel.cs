using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Core.Data.Catalog;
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
        var upgrades = catalog.GetUpgrades(figure.Entry);
        var pathBit = upgrades.Base.Count;
        var soulGemBit = pathBit + upgrades.PathA.Upgrades.Count;

        SkillPaths =
        [
            new("None", SkylanderSkillPath.None),
            new(upgrades.PathA.DisplayName, SkylanderSkillPath.PathA),
            new(upgrades.PathB.DisplayName, SkylanderSkillPath.PathB),
        ];
        Base = new("Basic", [.. upgrades.Base.Select(CreateSlot)]);
        PathA = CreatePath(upgrades.PathA, SkylanderSkillPath.PathA, pathBit);
        PathB = CreatePath(upgrades.PathB, SkylanderSkillPath.PathB, pathBit);
        Specials = [new("Soul Gem", [CreateSlot(upgrades.SoulGem, soulGemBit)]), .. CreateExtraAbility("Sky-Chi", upgrades.SkyChi), .. CreateExtraAbility("Wow Pow", catalog.GetWowPow(figure.Entry))];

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

    /// <summary>How many of the figure's upgrades are bought, as text.</summary>
    public string Summary => $"{_groups.Sum(group => group.Slots.Count(slot => slot.IsUnlocked))} of {_purchasableCount} bought";

    private UpgradeSlotViewModel CreateSlot(string name, int bit) => new(name, () => HasUpgrade(bit), () => ToggleUpgrade(bit));

    private UpgradeGroupViewModel CreatePath(UpgradePath path, SkylanderSkillPath value, int firstBit) => new(
        path.DisplayName,
        [.. path.Upgrades.Select((name, index) => new UpgradeSlotViewModel(
            name,
            () => IsOnPath(value) && HasUpgrade(firstBit + index),
            () => TogglePathUpgrade(value, firstBit + index)))],
        () => IsOnPath(value));

    private IEnumerable<UpgradeGroupViewModel> CreateExtraAbility(string title, string? name)
        => name is null ? [] : [new(title, [new(name, () => _figure.WowPowPurchased, () => _figure.WowPowPurchased = !_figure.WowPowPurchased)])];

    // Both paths share the same bits, so an upgrade can only be bought on the path the figure is on.
    private void TogglePathUpgrade(SkylanderSkillPath path, int bit)
    {
        if (IsOnPath(path))
            ToggleUpgrade(bit);
        else
            _figure.SkillPath = path;
    }

    private bool IsOnPath(SkylanderSkillPath path) => _figure.SkillPath == path;

    private bool HasUpgrade(int bit) => (_figure.UpgradesPurchased & (1 << bit)) != 0;

    private void ToggleUpgrade(int bit) => _figure.UpgradesPurchased ^= (byte)(1 << bit);

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(SkylanderFile.UpgradesPurchased) or nameof(SkylanderFile.SkillPath) or nameof(SkylanderFile.WowPowPurchased)))
            return;

        foreach (var group in _groups)
            group.Refresh();
        OnPropertyChanged(nameof(SelectedSkillPath));
        OnPropertyChanged(nameof(Summary));
    }
}
