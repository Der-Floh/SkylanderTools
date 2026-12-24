using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>How a catalog entry exists in the real world, which determines whether it can be placed on a portal.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SkyExistence>))]
public enum SkyExistence
{
    /// <summary>A physically released, scannable NFC figure.</summary>
    Normal,

    /// <summary>An unreleased prototype or internal figure with no retail tag.</summary>
    Prototype,

    /// <summary>A physically released, scannable NFC figure with no in-game skin/representation.</summary>
    Physical,

    /// <summary>A toy that only ever existed in-game/digitally and was never manufactured.</summary>
    Digital,

    /// <summary>A development placeholder or template, not a real figure.</summary>
    Placeholder,
}
