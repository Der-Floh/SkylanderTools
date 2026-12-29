using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Upgrades that belong together, such as those of a path.</summary>
/// <param name="title">The title of the group.</param>
/// <param name="slots">The upgrades of the group.</param>
/// <param name="description">What the upgrades have in common, or <see langword="null"/> if there is nothing to say.</param>
/// <param name="isActive">Reads whether the figure can have these upgrades, or <see langword="null"/> if it always can.</param>
public sealed class UpgradeGroupViewModel(string title, IReadOnlyList<UpgradeSlotViewModel> slots, string? description = null, Func<bool>? isActive = null) : ObservableObject
{
    public string Title => title;

    public string? Description => description;

    public IReadOnlyList<UpgradeSlotViewModel> Slots => slots;

    /// <summary>Whether the figure can have these upgrades, which it can't have of the path it isn't on.</summary>
    public bool IsActive => isActive?.Invoke() ?? true;

    /// <summary>Shows the figure's values again after they were changed.</summary>
    public void Refresh()
    {
        foreach (var slot in slots)
            slot.Refresh();
        OnPropertyChanged(nameof(IsActive));
    }
}
