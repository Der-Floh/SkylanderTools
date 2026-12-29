using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data;

/// <summary>A Skylanders game, in release order.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SkylanderGame>))]
public enum SkylanderGame
{
    /// <summary>Skylanders: Spyro's Adventure.</summary>
    [JsonStringEnumMemberName("Skylanders Spyro's Adventure")]
    SpyrosAdventure,

    /// <summary>Skylanders Giants.</summary>
    [JsonStringEnumMemberName("Skylanders Giants")]
    Giants,

    /// <summary>Skylanders SWAP Force.</summary>
    [JsonStringEnumMemberName("Skylanders SWAP Force")]
    SwapForce,

    /// <summary>Skylanders Trap Team.</summary>
    [JsonStringEnumMemberName("Skylanders Trap Team")]
    TrapTeam,

    /// <summary>Skylanders SuperChargers.</summary>
    [JsonStringEnumMemberName("Skylanders SuperChargers")]
    Superchargers,

    /// <summary>Skylanders Imaginators.</summary>
    [JsonStringEnumMemberName("Skylanders Imaginators")]
    Imaginators,
}
