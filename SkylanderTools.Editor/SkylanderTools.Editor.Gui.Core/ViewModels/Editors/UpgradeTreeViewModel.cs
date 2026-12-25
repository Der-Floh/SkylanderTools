using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>The upgrades of a Skylander: four base upgrades, one of two paths, the Soul Gem, and for some
/// figures an extra ability.</summary>
public sealed class UpgradeTreeViewModel : ObservableObject
{
    private const int BaseUpgradeCount = 4;
    private const int SoulGemBit = 7;

    private readonly SkylanderFile _figure;
    private readonly IReadOnlyList<UpgradeSlotViewModel> _slots;
    private readonly int _purchasableCount;

    /// <summary>The selectable paths.</summary>
    public IReadOnlyList<SkylanderSkillPath> SkillPaths { get; } =
        [SkylanderSkillPath.None, SkylanderSkillPath.PathA, SkylanderSkillPath.PathB];

    /// <summary>The upgrades that don't depend on a path.</summary>
    public IReadOnlyList<UpgradeSlotViewModel> BaseUpgrades { get; }

    /// <summary>The upgrades of path A.</summary>
    public IReadOnlyList<UpgradeSlotViewModel> PathAUpgrades { get; }

    /// <summary>The upgrades of path B.</summary>
    public IReadOnlyList<UpgradeSlotViewModel> PathBUpgrades { get; }

    /// <summary>The Soul Gem ability.</summary>
    public UpgradeSlotViewModel SoulGem { get; }

    /// <summary>The Wow Pow or Sky-Chi, or <see langword="null"/> if the figure has neither.</summary>
    public UpgradeSlotViewModel? ExtraAbility { get; }

    /// <summary>The path the figure is on, or <see langword="null"/> if it holds a value that doesn't exist.</summary>
    public SkylanderSkillPath? SelectedSkillPath
    {
        get => SkillPaths.Contains(_figure.SkillPath) ? _figure.SkillPath : null;
        set => _figure.SkillPath = value ?? _figure.SkillPath;
    }

    /// <summary>How many of the figure's upgrades are purchased, as text.</summary>
    public string Summary => $"{_slots.Count(slot => slot.IsUnlocked)} / {_purchasableCount} upgrades purchased";

    /// <summary>Creates the upgrade tree of a figure.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="shape">The upgrades this kind of figure offers.</param>
    public UpgradeTreeViewModel(SkylanderFile figure, UpgradeTreeShape shape)
    {
        _figure = figure;

        BaseUpgrades = [.. Enumerable.Range(0, BaseUpgradeCount).Select(bit => new UpgradeSlotViewModel(
            $"{bit + 1}", $"Upgrade {bit + 1}", bit == BaseUpgradeCount - 1, () => HasUpgrade(bit), () => ToggleUpgrade(bit)))];
        PathAUpgrades = CreatePath(SkylanderSkillPath.PathA, "A", shape.PathLength);
        PathBUpgrades = CreatePath(SkylanderSkillPath.PathB, "B", shape.PathLength);
        SoulGem = new("SG", "Soul Gem", isLast: true, () => HasUpgrade(SoulGemBit), () => ToggleUpgrade(SoulGemBit));
        ExtraAbility = shape.ExtraAbility is { } ability
            ? new(ability.Abbreviation, ability.Name, isLast: true, () => figure.WowPowPurchased, () => figure.WowPowPurchased = !figure.WowPowPurchased)
            : null;

        _slots = [.. BaseUpgrades, .. PathAUpgrades, .. PathBUpgrades, SoulGem, .. ExtraAbility is null ? [] : new[] { ExtraAbility }];
        _purchasableCount = _slots.Count - shape.PathLength;
        figure.PropertyChanged += OnFigureChanged;
    }

    private IReadOnlyList<UpgradeSlotViewModel> CreatePath(SkylanderSkillPath path, string suffix, int length)
        => [.. Enumerable.Range(BaseUpgradeCount, length).Select(bit => new UpgradeSlotViewModel(
            $"{bit + 1}{suffix}", $"Upgrade {bit + 1}", bit == BaseUpgradeCount + length - 1,
            () => _figure.SkillPath == path && HasUpgrade(bit),
            () => TogglePathUpgrade(path, bit)))];

    // Both paths share the same bits, so an upgrade can only be bought on the path the figure is on.
    private void TogglePathUpgrade(SkylanderSkillPath path, int bit)
    {
        if (_figure.SkillPath == path)
            ToggleUpgrade(bit);
        else
            _figure.SkillPath = path;
    }

    private bool HasUpgrade(int bit) => (_figure.UpgradesPurchased & (1 << bit)) != 0;

    private void ToggleUpgrade(int bit) => _figure.UpgradesPurchased ^= (byte)(1 << bit);

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(SkylanderFile.UpgradesPurchased) or nameof(SkylanderFile.SkillPath) or nameof(SkylanderFile.WowPowPurchased)))
            return;

        foreach (var slot in _slots)
            slot.Refresh();
        OnPropertyChanged(nameof(SelectedSkillPath));
        OnPropertyChanged(nameof(Summary));
    }
}
