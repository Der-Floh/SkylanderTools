using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The quests of a game. Every Skylander has the six shared ones, two of its element and one of its own.</summary>
public sealed partial class GameQuests : ObservableObject
{
    /// <summary>The quests that every Skylander has.</summary>
    [ObservableProperty]
    public partial ObservableCollection<QuestEntry> Shared { get; set; } = [];

    /// <summary>The quests that depend on the element, in the order in which figures store them.</summary>
    [ObservableProperty]
    public partial ObservableCollection<QuestEntry> Elemental { get; set; } = [];

    /// <summary>The quests that only one Skylander has. Skylanders without one have no quests at all.</summary>
    [ObservableProperty]
    public partial ObservableCollection<QuestEntry> Individual { get; set; } = [];
}
