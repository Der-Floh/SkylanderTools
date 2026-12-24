using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json.Serialization;

using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Common.Core.Extensions;

/// <summary>Helpers for <see cref="SkylanderGame"/>.</summary>
public static class SkylanderGameExtensions
{
    private static readonly ConcurrentDictionary<SkylanderGame, string> DisplayNameCache = new();

    extension(SkylanderGame game)
    {
        /// <summary>The game's title, exactly as it appears in database.jsonc.</summary>
        public string DisplayName => DisplayNameCache.GetOrAdd(game, ResolveDisplayName);
    }

    private static string ResolveDisplayName(SkylanderGame game)
    {
        var field = typeof(SkylanderGame).GetField(game.ToString())
            ?? throw new ArgumentOutOfRangeException(nameof(game), game, "Not a defined SkylanderGame value.");

        return field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
            ?? throw new InvalidOperationException($"{game} is missing a {nameof(JsonStringEnumMemberNameAttribute)}.");
    }
}
