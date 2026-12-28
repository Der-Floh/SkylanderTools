using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A quest that Giants or SWAP Force gives a Skylander.</summary>
public sealed partial class QuestEntry : ObservableObject
{
    /// <summary>The ids of the Skylander that has the quest, or none if a whole element or all Skylanders have it.</summary>
    [ObservableProperty]
    public partial ObservableCollection<int> Ids { get; set; } = [];

    /// <summary>The element that has the quest, or <see langword="null"/> if it doesn't depend on one.</summary>
    [ObservableProperty]
    public partial SkylanderElement? Element { get; set; }

    /// <summary>The name of the quest.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <summary>What to do for it.</summary>
    [ObservableProperty]
    public partial string? Description { get; set; }

    /// <summary>How often or how much of it. A quest that has to be done in one go has the goal 1, as figures only store whether it
    /// was done.</summary>
    [ObservableProperty]
    public partial int Goal { get; set; }

    /// <summary>How much a figure stores for one of the units that the goal is in, such as the inches of a foot.</summary>
    [ObservableProperty]
    public partial int Scale { get; set; } = 1;

    /// <inheritdoc/>
    public override string ToString() => DisplayName ?? string.Empty;
}
