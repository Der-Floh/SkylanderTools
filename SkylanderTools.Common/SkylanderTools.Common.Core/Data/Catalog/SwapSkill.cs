using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The way a SWAP Force figure moves, which opens the SWAP Zones of its kind.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SwapSkill>))]
public enum SwapSkill
{
    Bounce,
    Climb,
    Dig,
    Rocket,
    Sneak,
    Speed,
    Spin,
    Teleport,
}
