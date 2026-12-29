using System.Diagnostics;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Puts halves of SWAP Force figures together like a game has to: it looks at the portal from time to time and goes through the slots one after
/// another. It can't know which halves belong together, so a new one completes the first figure that lacks it.</summary>
internal sealed class FakeGame
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(22);

    private readonly List<(int? Top, int? Bottom)> _figures = [];
    private readonly List<(long Timestamp, int Slot, int CharacterId, bool IsAdded)> _changes = [];

    /// <summary>The figures that the game sees, by the ids of their halves.</summary>
    public string Figures
    {
        get
        {
            CatchUp();
            return string.Join(" ", _figures.Select(figure => $"{figure.Top}+{figure.Bottom}").Order());
        }
    }

    public void Add(int slot, int characterId) => _changes.Add((Stopwatch.GetTimestamp(), slot, characterId, IsAdded: true));

    public void Remove(int slot, int characterId) => _changes.Add((Stopwatch.GetTimestamp(), slot, characterId, IsAdded: false));

    /// <summary>Looks at everything that has changed so far.</summary>
    public void CatchUp()
    {
        while (_changes.Count > 0)
        {
            var poll = _changes.TakeWhile(change => Stopwatch.GetElapsedTime(_changes[0].Timestamp, change.Timestamp) < PollInterval).ToList();
            foreach (var (_, _, characterId, isAdded) in poll.GroupBy(change => change.Slot).OrderBy(slot => slot.Key).SelectMany(slot => slot))
                Apply(characterId, isAdded);
            _changes.RemoveRange(0, poll.Count);
        }
    }

    private void Apply(int characterId, bool isAdded)
    {
        var isTop = characterId is >= 2000 and < 2016;
        if (!isTop && characterId is < 1000 or >= 1016)
            return;

        var (before, after) = isAdded ? ((int?)null, (int?)characterId) : (characterId, null);
        var index = _figures.FindIndex(figure => (isTop ? figure.Top : figure.Bottom) == before);
        if (index < 0)
            _figures.Add(isTop ? (after, null) : (null, after));
        else
            _figures[index] = isTop ? (after, _figures[index].Bottom) : (_figures[index].Top, after);
        _figures.Remove((null, null));
    }
}
