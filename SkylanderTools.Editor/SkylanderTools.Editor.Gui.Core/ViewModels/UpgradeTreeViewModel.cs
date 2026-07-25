using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Editor.Gui.Core.Display;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

/// <summary>Config-driven view model backing every game's upgrade tree. Bit layout: base bits at
/// [0, BaseUpgradeCount), path bits at [BaseUpgradeCount, +PathDepth), final bit at the end.</summary>
public sealed partial class UpgradeTreeViewModel : ObservableObject
{
    private readonly UpgradeTreeConfig _config;

    /// <summary>Raised whenever the purchased upgrades or selected path change.</summary>
    public event Action? Changed;

    /// <summary>Whether the tree exposes a final (e.g. Soul Gem) slot.</summary>
    public bool HasFinalSlot => _config.HasFinalSlot;

    /// <summary>Whether the tree exposes a Wow Pow slot.</summary>
    public bool ShowWowPow => _config.ShowWowPow;

    /// <summary>The selectable skill paths (None, A, B).</summary>
    public IReadOnlyList<SkylanderSkillPath> SkillPaths { get; } =
        [SkylanderSkillPath.None, SkylanderSkillPath.PathA, SkylanderSkillPath.PathB];

    /// <summary>The shared base upgrade slots.</summary>
    public ObservableCollection<UpgradeSlotViewModel> SharedUpgrades { get; }

    /// <summary>Path A's upgrade slots.</summary>
    public ObservableCollection<UpgradeSlotViewModel> PathAUpgrades { get; }

    /// <summary>Path B's upgrade slots.</summary>
    public ObservableCollection<UpgradeSlotViewModel> PathBUpgrades { get; }

    /// <summary>The final slot, or <see langword="null"/> when the tree has none.</summary>
    public UpgradeSlotViewModel? FinalUpgrade { get; }

    /// <summary>The Wow Pow slot, or <see langword="null"/> when not applicable.</summary>
    public UpgradeSlotViewModel? WowPowUpgrade { get; }

    /// <summary>The bitmask of purchased upgrades.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpgradesPurchasedCount), nameof(UpgradesPurchasedDisplay))]
    public partial byte UpgradesPurchased { get; set; }

    /// <summary>The figure's selected skill path.</summary>
    [ObservableProperty]
    public partial SkylanderSkillPath SelectedSkillPath { get; set; }

    private int TotalSlotCount => _config.BaseUpgradeCount + _config.PathDepth + (_config.HasFinalSlot ? 1 : 0);

    /// <summary>How many upgrade bits are set.</summary>
    public int UpgradesPurchasedCount
    {
        get
        {
            var count = 0;
            for (var mask = UpgradesPurchased; mask != 0; mask >>= 1)
            {
                if ((mask & 1) != 0)
                    count++;
            }
            return count;
        }
    }

    /// <summary>The "N / M upgrades purchased" summary text.</summary>
    public string UpgradesPurchasedDisplay => $"{UpgradesPurchasedCount} / {TotalSlotCount} upgrades purchased";

    /// <summary>Builds the tree's slots from <paramref name="config"/>.</summary>
    public UpgradeTreeViewModel(UpgradeTreeConfig config)
    {
        _config = config;

        SharedUpgrades = [.. Enumerable.Range(0, config.BaseUpgradeCount)
            .Select(i => new UpgradeSlotViewModel { Index = i, Number = i + 1, Name = $"Upgrade {i + 1}", IsLast = i == config.BaseUpgradeCount - 1 })];

        PathAUpgrades = BuildPathUpgrades(config.BaseUpgradeCount, config.PathDepth, config.PathAEndLabel, "A", config.PathAEndAbbreviation);
        PathBUpgrades = BuildPathUpgrades(config.BaseUpgradeCount, config.PathDepth, config.PathBEndLabel, "B", config.PathBEndAbbreviation);

        FinalUpgrade = config.HasFinalSlot
            ? new UpgradeSlotViewModel { Index = 0, Number = config.BaseUpgradeCount + config.PathDepth + 1, Name = config.FinalSlotLabel, Abbreviation = config.FinalSlotAbbreviation }
            : null;

        // Permanently locked - the backing bit(s) are unverified, so this slot never reads or
        // writes UpgradesPurchased, unlike every other slot above.
        WowPowUpgrade = config.ShowWowPow
            ? new UpgradeSlotViewModel { Index = -1, Number = TotalSlotCount + 1, Name = "Wow Pow (unverified)", Abbreviation = "WP" }
            : null;
    }

    private static ObservableCollection<UpgradeSlotViewModel> BuildPathUpgrades(
        int baseCount, int pathDepth, string? endLabel, string pathSuffix, string? endAbbreviation)
        => [.. Enumerable.Range(0, pathDepth).Select(i =>
        {
            var isLast = i == pathDepth - 1;
            var number = baseCount + i + 1;
            return new UpgradeSlotViewModel
            {
                Index = i,
                Number = number,
                Name = isLast && endLabel is not null ? endLabel : $"Upgrade {number}",
                IsLast = isLast,
                PathSuffix = pathSuffix,
                Abbreviation = isLast ? endAbbreviation : null,
            };
        })];

    /// <summary>Loads the purchased-upgrade bits and selected path from a figure.</summary>
    public void Load(byte upgradesPurchased, SkylanderSkillPath skillPath)
    {
        UpgradesPurchased = upgradesPurchased;
        SelectedSkillPath = skillPath;
    }

    partial void OnUpgradesPurchasedChanged(byte value)
    {
        for (var i = 0; i < _config.BaseUpgradeCount; i++)
            SharedUpgrades[i].IsUnlocked = (value & (1 << i)) != 0;

        if (FinalUpgrade is not null)
            FinalUpgrade.IsUnlocked = (value & (1 << (_config.BaseUpgradeCount + _config.PathDepth))) != 0;

        RefreshPathUpgradeDisplay();
        Changed?.Invoke();
    }

    partial void OnSelectedSkillPathChanged(SkylanderSkillPath value)
    {
        RefreshPathUpgradeDisplay();
        Changed?.Invoke();
    }

    // Only the active path's row reflects the real bits; both rows share the same underlying bits.
    private void RefreshPathUpgradeDisplay()
    {
        for (var i = 0; i < _config.PathDepth; i++)
        {
            var bitSet = (UpgradesPurchased & (1 << (_config.BaseUpgradeCount + i))) != 0;
            PathAUpgrades[i].IsUnlocked = SelectedSkillPath == SkylanderSkillPath.PathA && bitSet;
            PathBUpgrades[i].IsUnlocked = SelectedSkillPath == SkylanderSkillPath.PathB && bitSet;
        }
    }

    [RelayCommand]
    private void ToggleSharedUpgrade(UpgradeSlotViewModel slot)
        => UpgradesPurchased = (byte)(UpgradesPurchased ^ (1 << slot.Index));

    [RelayCommand]
    private void ToggleFinalUpgrade()
    {
        if (FinalUpgrade is null)
            return;

        UpgradesPurchased = (byte)(UpgradesPurchased ^ (1 << (_config.BaseUpgradeCount + _config.PathDepth)));
    }

    [RelayCommand]
    private void TogglePathAUpgrade(UpgradeSlotViewModel slot)
    {
        if (SelectedSkillPath != SkylanderSkillPath.PathA)
        {
            SelectedSkillPath = SkylanderSkillPath.PathA;
            return;
        }

        UpgradesPurchased = (byte)(UpgradesPurchased ^ (1 << (_config.BaseUpgradeCount + slot.Index)));
    }

    [RelayCommand]
    private void TogglePathBUpgrade(UpgradeSlotViewModel slot)
    {
        if (SelectedSkillPath != SkylanderSkillPath.PathB)
        {
            SelectedSkillPath = SkylanderSkillPath.PathB;
            return;
        }

        UpgradesPurchased = (byte)(UpgradesPurchased ^ (1 << (_config.BaseUpgradeCount + slot.Index)));
    }
}
