using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The upgrades of a Skylander: four base upgrades, one of two paths, the Soul Gem, and for some
/// figures an extra ability.</summary>
public sealed class UpgradeTreeViewModel : ObservableObject
{
    private const int BaseUpgradeCount = 4;
    private const int SoulGemBit = 7;

    private readonly SkylanderFile _figure;
    private readonly IReadOnlyList<UpgradeSlotViewModel> _slots;
    private readonly int _purchasableCount;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="shape">The upgrades this kind of figure offers.</param>
    public UpgradeTreeViewModel(SkylanderFile figure, UpgradeTreeShape shape)
    {
        _figure = figure;

        BaseUpgrades = [.. Enumerable.Range(0, BaseUpgradeCount).Select(bit => new UpgradeSlotViewModel(
            $"{bit + 1}", $"Upgrade {bit + 1}", isFirst: bit == 0, () => HasUpgrade(bit), () => ToggleUpgrade(bit)))];
        PathAUpgrades = CreatePath(SkylanderSkillPath.PathA, "A", shape.PathLength);
        PathBUpgrades = CreatePath(SkylanderSkillPath.PathB, "B", shape.PathLength);

        var soulGem = new UpgradeSlotViewModel("Soul Gem", "Soul Gem", isFirst: true, () => HasUpgrade(SoulGemBit), () => ToggleUpgrade(SoulGemBit));
        FinalUpgrades = shape.ExtraAbility is { } ability
            ? [soulGem, new(ability.Name, ability.Name, isFirst: false, () => figure.WowPowPurchased, () => figure.WowPowPurchased = !figure.WowPowPurchased)]
            : [soulGem];

        _slots = [.. BaseUpgrades, .. PathAUpgrades, .. PathBUpgrades, .. FinalUpgrades];
        _purchasableCount = _slots.Count - shape.PathLength;
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The selectable paths.</summary>
    public IReadOnlyList<Choice<SkylanderSkillPath>> SkillPaths { get; } =
        [new("None", SkylanderSkillPath.None), new("Path A", SkylanderSkillPath.PathA), new("Path B", SkylanderSkillPath.PathB)];

    /// <summary>The upgrades that don't depend on a path.</summary>
    public IReadOnlyList<UpgradeSlotViewModel> BaseUpgrades { get; }

    public IReadOnlyList<UpgradeSlotViewModel> PathAUpgrades { get; }

    public IReadOnlyList<UpgradeSlotViewModel> PathBUpgrades { get; }

    /// <summary>The Soul Gem, and the Wow Pow or Sky-Chi if the figure has one of them.</summary>
    public IReadOnlyList<UpgradeSlotViewModel> FinalUpgrades { get; }

    public bool IsOnPathA => _figure.SkillPath == SkylanderSkillPath.PathA;

    public bool IsOnPathB => _figure.SkillPath == SkylanderSkillPath.PathB;

    /// <summary>The path the figure is on, or <see langword="null"/> if it holds a value that doesn't exist.</summary>
    public Choice<SkylanderSkillPath>? SelectedSkillPath
    {
        get => SkillPaths.FirstOrDefault(path => path.Value == _figure.SkillPath);
        set => _figure.SkillPath = value?.Value ?? _figure.SkillPath;
    }

    /// <summary>How many of the figure's upgrades are bought, as text.</summary>
    public string Summary => $"{_slots.Count(slot => slot.IsUnlocked)} of {_purchasableCount} bought";

    private IReadOnlyList<UpgradeSlotViewModel> CreatePath(SkylanderSkillPath path, string suffix, int length)
        => [.. Enumerable.Range(BaseUpgradeCount, length).Select(bit => new UpgradeSlotViewModel(
            $"{bit + 1}{suffix}", $"Upgrade {bit + 1}", isFirst: bit == BaseUpgradeCount,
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
        OnPropertyChanged(nameof(IsOnPathA));
        OnPropertyChanged(nameof(IsOnPathB));
        OnPropertyChanged(nameof(Summary));
    }
}
