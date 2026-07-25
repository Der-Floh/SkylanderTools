using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The category of a villain-capturing trap.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TrapSubType>))]
public enum TrapSubType
{
    /// <summary>The special trap used to capture Kaos.</summary>
    KaosTrap,
}
