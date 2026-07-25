using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The category of a Skylander figure, where it differs from a standard Skylander.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SkylanderSubType>))]
public enum SkylanderSubType
{
    /// <summary>An oversized Giants-era figure.</summary>
    Giant,

    /// <summary>A Trap Team Sidekick figure.</summary>
    Sidekick,

    /// <summary>A small Mini figure.</summary>
    Mini,

    /// <summary>An Imaginators Creation Crystal with a customizable battle class.</summary>
    CreationCrystal,

    /// <summary>A capturable villain figure.</summary>
    Villain,

    /// <summary>A Trap Team Trap Master figure.</summary>
    TrapMaster,

    /// <summary>An Imaginators Sensei, whose skill paths end in a Soul Gem/Sky-Chi reward instead of a shared final upgrade.</summary>
    Sensei,

    /// <summary>A SWAP Force figure that splits into an interchangeable top and bottom half, each edited as its own <see cref="SkylanderTools.Common.Core.Data.Figures.SkylanderFile"/>.</summary>
    Swappable,
}
