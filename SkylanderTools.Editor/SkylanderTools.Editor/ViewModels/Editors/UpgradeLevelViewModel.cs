namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>How often an upgrade of a vehicle was bought.</summary>
/// <param name="Name">The name of the upgrade.</param>
/// <param name="IconKey">The resource key of its icon.</param>
/// <param name="Level">How often it was bought.</param>
public sealed record UpgradeLevelViewModel(string Name, string IconKey, int Level)
{
    private const int MaxLevel = 5;

    public string Text => $"{Level} of {MaxLevel}";

    /// <summary>One entry per level, which tells whether it was bought.</summary>
    public IReadOnlyList<bool> Pips { get; } = [.. Enumerable.Range(0, MaxLevel).Select(index => index < Level)];
}
