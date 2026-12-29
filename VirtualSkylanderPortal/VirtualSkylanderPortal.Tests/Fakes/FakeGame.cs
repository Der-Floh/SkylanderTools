using System.Diagnostics;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Puts halves of SWAP Force figures together like a game has to: it looks at the portal from time to time and goes through the slots one after
/// another. It can't know which halves belong together, so a new one completes the first figure that lacks it.</summary>
internal sealed class FakeGame
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(22);

    private readonly List<(Chip? Top, Chip? Bottom)> _figures = [];
    private readonly List<Change> _changes = [];

    /// <summary>The figures that the game sees, by the ids of their halves.</summary>
    public string Figures
    {
        get
        {
            CatchUp();
            return string.Join(" ", _figures.Select(figure => $"{figure.Top?.CharacterId}+{figure.Bottom?.CharacterId}").Order());
        }
    }

    public void Add(int slot, int characterId) => _changes.Add(new Change(Stopwatch.GetTimestamp(), new Chip(slot, characterId), IsAdded: true));

    public void Remove(int slot, int characterId) => _changes.Add(new Change(Stopwatch.GetTimestamp(), new Chip(slot, characterId), IsAdded: false));

    /// <summary>Looks at everything that has changed so far.</summary>
    public void CatchUp()
    {
        while (_changes.Count > 0)
        {
            var poll = TakePoll();
            foreach (var change in poll.OrderBy(change => change.Chip.Slot))
                Apply(change.Chip, change.IsAdded);
            _changes.RemoveRange(0, poll.Count);
        }
    }

    // RPCS3 reports the changes of a slot one by one, so a game sees a slot empty before the next figure is on it.
    private List<Change> TakePoll()
    {
        HashSet<int> slots = [];
        return [.. _changes.TakeWhile(change => slots.Add(change.Chip.Slot) && Stopwatch.GetElapsedTime(_changes[0].Timestamp, change.Timestamp) < PollInterval)];
    }

    private void Apply(Chip chip, bool isAdded)
    {
        var isTop = chip.CharacterId is >= 2000 and < 2016;
        if (!isTop && chip.CharacterId is < 1000 or >= 1016)
            return;

        var (before, after) = isAdded ? ((Chip?)null, chip) : (chip, null);
        var index = _figures.FindIndex(figure => (isTop ? figure.Top : figure.Bottom) == before);
        if (index < 0)
            _figures.Add(isTop ? (after, null) : (null, after));
        else
            _figures[index] = isTop ? (after, _figures[index].Bottom) : (_figures[index].Top, after);
        _figures.Remove((null, null));
    }

    private sealed record Chip(int Slot, int CharacterId);

    private sealed record Change(long Timestamp, Chip Chip, bool IsAdded);
}
