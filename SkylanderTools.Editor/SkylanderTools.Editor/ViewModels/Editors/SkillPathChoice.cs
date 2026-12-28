using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A path to choose for a Skylander.</summary>
/// <param name="Name">The name of the path.</param>
/// <param name="Value">The value that the figure stores for it.</param>
/// <param name="Description">What its upgrades improve, or <see langword="null"/> if that isn't known.</param>
public sealed record SkillPathChoice(string Name, SkylanderSkillPath Value, string? Description = null)
{
    public override string ToString() => Name;
}
