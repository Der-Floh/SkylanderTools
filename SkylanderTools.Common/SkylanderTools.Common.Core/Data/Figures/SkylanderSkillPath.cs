namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Which of a Skylander's two upgrade paths is currently selected.</summary>
public enum SkylanderSkillPath : byte
{
    /// <summary>No path selected yet.</summary>
    None = 0,

    /// <summary>The first upgrade path.</summary>
    PathA = 1,

    /// <summary>The second upgrade path.</summary>
    PathB = 3,
}
