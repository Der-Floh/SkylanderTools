using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

/// <summary>One slot in an upgrade tree - its position, name, and unlocked state.</summary>
public sealed partial class UpgradeSlotViewModel : ObservableObject
{
    /// <summary>The slot's bit index within its group.</summary>
    [ObservableProperty]
    public partial int Index { get; set; }

    /// <summary>The slot's 1-based sequence number across the whole tree.</summary>
    [ObservableProperty]
    public partial int Number { get; set; }

    /// <summary>The slot's display name.</summary>
    [ObservableProperty]
    public partial string Name { get; set; } = "";

    /// <summary>Whether the upgrade is purchased/unlocked.</summary>
    [ObservableProperty]
    public partial bool IsUnlocked { get; set; }

    /// <summary>Whether this is the last slot in its group.</summary>
    [ObservableProperty]
    public partial bool IsLast { get; set; }

    /// <summary>Optional short label (e.g. "SG"); overrides the number-based label when set.</summary>
    public string? Abbreviation { get; init; }

    /// <summary>Path suffix ("A"/"B") appended to number-based labels.</summary>
    public string PathSuffix { get; init; } = string.Empty;

    /// <summary>The compact label shown on the slot.</summary>
    public string DisplayLabel => Abbreviation ?? $"{Number}{PathSuffix}";
}
