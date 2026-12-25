using System.Text.Json.Serialization;

using SkylanderTools.Common.Avalonia.Data.Settings;

namespace SkylanderTools.Common.Avalonia.Repository.SettingsRepo;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
