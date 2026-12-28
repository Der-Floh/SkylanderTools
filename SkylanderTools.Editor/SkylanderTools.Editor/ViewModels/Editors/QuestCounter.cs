namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Where a figure stores the progress of a quest.</summary>
/// <param name="Property">The name of the property that holds the progress.</param>
/// <param name="Read">Reads the progress.</param>
/// <param name="Write">Changes the progress.</param>
public sealed record QuestCounter(string Property, Func<int> Read, Action<int> Write);
