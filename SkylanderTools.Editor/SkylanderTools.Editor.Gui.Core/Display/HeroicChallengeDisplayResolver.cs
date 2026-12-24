using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Editor.Gui.Core.Display;

/// <summary>One heroic-challenge row for the challenges list.</summary>
/// <param name="Name">The challenge name.</param>
/// <param name="IconPath">The associated figure icon path, or <see langword="null"/>.</param>
/// <param name="IsComplete">Whether the challenge is complete.</param>
/// <param name="BitIndex">The challenge's bit position in the completion mask.</param>
public sealed record HeroicChallengeRow(string Name, string? IconPath, bool IsComplete, int BitIndex)
{
    /// <summary>"Complete" or "Incomplete" for display.</summary>
    public string StatusDisplay => IsComplete ? "Complete" : "Incomplete";

    /// <summary>Full opacity when complete, dimmed otherwise.</summary>
    public double IconOpacity => IsComplete ? 1.0 : 0.4;
}

/// <summary>Expands a heroic-challenge completion mask into display rows.</summary>
public static class HeroicChallengeDisplayResolver
{
    /// <summary>Builds a row per catalog heroic challenge, marking each complete per <paramref name="heroicChallenges"/>.</summary>
    /// <param name="heroicChallenges">The 64-bit completion mask.</param>
    /// <param name="repository">The catalog used to resolve challenge names and icons.</param>
    public static IReadOnlyList<HeroicChallengeRow> Resolve(ulong heroicChallenges, ISkylanderRepository repository)
    {
        var challenges = repository.Games.SelectMany(g => g.HeroicChallenges).OrderBy(c => c.Bit);
        return [.. challenges.Select(challenge =>
        {
            var entry = repository.FindEntry((ushort)challenge.Id);
            var iconPath = SkyAssets.ResolveIconPath(entry);
            var isComplete = (heroicChallenges & (1UL << challenge.Bit)) != 0;
            return new HeroicChallengeRow(challenge.ToString(), iconPath, isComplete, challenge.Bit);
        })];
    }
}
