using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The category of a collectible item.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ItemSubType>))]
public enum ItemSubType
{
    /// <summary>An item that grants a passive effect.</summary>
    MagicItem,

    /// <summary>An item that unlocks a new game level/adventure pack.</summary>
    AdventurePack,

    /// <summary>A collectible trophy.</summary>
    Trophy,

    /// <summary>A self-controlling, AI-piloted companion or weapon that follows and attacks for the Skylander.</summary>
    BattleItem,
}
