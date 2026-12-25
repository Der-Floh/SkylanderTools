using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Cli;

/// <summary>
/// Resolves a dotted property path (e.g. "Nickname", "Entry.Game") against a loaded
/// <see cref="SkyFile"/> via reflection, for the CLI's --getinfo and dedicated flags.
/// </summary>
internal static class PropertyPathResolver
{
    private const BindingFlags LookupFlags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;

    /// <summary>
    /// Walks <paramref name="dottedPath"/> segment by segment. For the first segment only, if it
    /// isn't found directly on <paramref name="root"/>, falls back to <see cref="SkyFile.Entry"/> -
    /// this is what lets "DisplayName" resolve to "Entry.DisplayName" without an explicit prefix.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "SkylanderTools.Common.Core is rooted via TrimmerRootAssembly in the csproj, so every property on every reachable type stays reflectable.")]
    public static (bool Success, object? Value, string? Error) ResolvePath(SkyFile root, string dottedPath)
    {
        var segments = dottedPath.Split(['.'], StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
            return (false, null, "Property path cannot be empty.");

        object? current = root;
        var currentType = root.GetType();

        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            if (current is null)
                return (false, null, $"Property '{segment}' can't be read, because {segments[i - 1]} is null.");

            var property = currentType.GetProperty(segment, LookupFlags);

            if (property is null && i == 0)
            {
                if (root.Entry is not { } entry)
                    return (false, null, $"Property '{segment}' not found on {currentType.Name}, and Entry is null.");

                property = entry.GetType().GetProperty(segment, LookupFlags);
                if (property is not null)
                    current = entry;
            }

            if (property is null)
                return (false, null, $"Property '{segment}' not found on {currentType.Name}.");

            current = property.GetValue(current);
            currentType = current?.GetType() ?? property.PropertyType;
        }

        return (true, current, null);
    }

    public static string FormatValue(object? value) => value switch
    {
        null => "<null>",
        string s => s,
        IEnumerable enumerable => string.Join(", ", enumerable.Cast<object?>().Select(FormatValue)),
        _ => value.ToString() ?? "<null>",
    };
}
