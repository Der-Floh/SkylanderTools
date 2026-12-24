using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data;

/// <summary>A Skylander's elemental affinity.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SkylanderElement>))]
public enum SkylanderElement
{
    /// <summary>The Fire element.</summary>
    Fire,

    /// <summary>The Water element.</summary>
    Water,

    /// <summary>The Earth element.</summary>
    Earth,

    /// <summary>The Life element.</summary>
    Life,

    /// <summary>The Air element.</summary>
    Air,

    /// <summary>The Tech element.</summary>
    Tech,

    /// <summary>The Magic element.</summary>
    Magic,

    /// <summary>The Undead element.</summary>
    Undead,

    /// <summary>The Light element.</summary>
    Light,

    /// <summary>The Dark element.</summary>
    Dark,

    /// <summary>The Kaos element.</summary>
    Kaos,
}
