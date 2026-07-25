using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data;

/// <summary>The broad category of a physical figure/object placed on the portal.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SkyObjectType>))]
public enum SkyObjectType
{
    /// <summary>A Skylander figure.</summary>
    Skylander,

    /// <summary>A collectible item (e.g. a trophy or story scroll).</summary>
    Item,

    /// <summary>A vehicle figure.</summary>
    Vehicle,

    /// <summary>A trap used to capture villains.</summary>
    Trap,

    /// <summary>An Imaginators Creation Crystal used to select an Imaginator's element.</summary>
    CreationCrystal,
}
