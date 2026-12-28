using System.Collections.Frozen;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The icons of the quests, which show what to do for them.</summary>
internal static class QuestIcons
{
    private const string OwnQuest = "FigureIcon";

    private static readonly FrozenDictionary<string, string> KeysByQuest = new Dictionary<string, string>
    {
        ["Monster Masher"] = "EnemyIcon",
        ["Badguy Basher"] = "EnemyIcon",
        ["Chow Hound"] = "FoodIcon",
        ["Fruit Frontiersman"] = "FoodIcon",
        ["Arena Artist"] = "ArenaIcon",
        ["Flawless Challenger"] = "ArenaIcon",
        ["Battle Champ"] = "BattleIcon",
        ["True Gladiator"] = "BattleIcon",
        ["Heroic Challenger"] = "MedalIcon",
        ["Totally Maxed Out"] = "MedalIcon",
        ["Elementalist"] = "ElementIcon",

        ["From Above"] = "FallIcon",
        ["Geronimo!"] = "FallIcon",
        ["Skylooter"] = "GoldIcon",

        ["Wrecker"] = "DestructionIcon",
        ["Stonesmith"] = "BlockIcon",
        ["Savior Of The Land"] = "RescueIcon",
        ["Unearther"] = "DiggingIcon",

        ["Bombardier"] = "BombIcon",
        ["Steamer"] = "WaterIcon",
        ["Mega Melter"] = "IceIcon",

        ["Extinguisher"] = "ExtinguisherIcon",
        ["Waterfall"] = "EdgeIcon",
        ["A-Fish-Ionado"] = "FishingIcon",

        ["Fully Stocked"] = "HealthIcon",
        ["Melon Maestro"] = "TargetIcon",
        ["Defender of Life"] = "ProtectionIcon",

        ["Bossed Around"] = "BossIcon",
        ["By A Thread"] = "BoneIcon",
        ["Witherer"] = "PlantIcon",
        ["Back From The Brink"] = "LowHealthIcon",

        ["Puzzle Power"] = "PuzzleIcon",
        ["Warp Whomper"] = "TeleporterIcon",
        ["Mage Rivalry"] = "EyeIcon",

        ["Magic Isn't Might"] = "MagicIcon",
        ["Cracker"] = "KeyIcon",
        ["Out-Teched"] = "MachineIcon",
        ["Problem Solver"] = "LockIcon",
    }.ToFrozenDictionary();

    /// <summary>Gets the resource key of a quest's icon. The quests that only one Skylander has share one.</summary>
    /// <param name="quest">The name of the quest.</param>
    public static string GetKey(string? quest) => KeysByQuest.GetValueOrDefault(quest ?? string.Empty, OwnQuest);
}
