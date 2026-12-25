using System.Text.Json;
using System.Text.Json.Serialization;

namespace SkylanderTools.Common.Core.Data.Catalog;

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip)]
[JsonSerializable(typeof(SkyObjectDatabase))]
internal sealed partial class SkyObjectDatabaseJsonContext : JsonSerializerContext;
