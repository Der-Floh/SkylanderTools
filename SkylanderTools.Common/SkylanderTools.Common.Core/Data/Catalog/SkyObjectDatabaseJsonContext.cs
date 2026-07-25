using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data.Catalog;

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(SkyObjectDatabase))]
internal sealed partial class SkyObjectDatabaseJsonContext : JsonSerializerContext;
