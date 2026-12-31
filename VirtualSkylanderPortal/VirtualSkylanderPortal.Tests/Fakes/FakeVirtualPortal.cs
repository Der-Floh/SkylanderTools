using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.PortalServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>A portal in memory that follows the rules of RPCS3: a figure can only be placed on a free slot
/// and only be removed from an occupied one.</summary>
internal sealed class FakeVirtualPortal : IVirtualPortal
{
    public const int SlotCount = 8;

    private readonly SortedDictionary<int, LoadedFigure> _figures = [];

    public FakeVirtualPortal() => Store = new FakeFigureStore(this);

    /// <summary>The files that the app puts on the portal.</summary>
    public FakeFigureStore Store { get; }

    public string Name { get; init; } = "Fake";

    public FakeGame Game { get; } = new();

    public bool IsOnline { get; set; } = true;

    public TimeSpan Delay { get; set; }

    public string? NextFailure { get; set; }

    public Dictionary<int, string> OpenFiles { get; } = [];

    public string Content => string.Join(" ", _figures.Values.Select(figure => $"{figure.Slot}:{figure.CharacterId}/{figure.Variant}"));

    /// <summary>Creates a service that only knows this portal. It doesn't wait for a game to put halves together.</summary>
    public VirtualPortalService CreateService()
        => new(new VirtualPortalSelector([this]), Store, TestCatalog.Repository) { PairingTime = TimeSpan.Zero };

    /// <summary>Loads a figure like somebody does it in the emulator, from a file the app doesn't know.</summary>
    public void Load(int slot, ushort characterId, ushort variant)
    {
        _figures.Add(slot, new LoadedFigure(slot, characterId, variant));
        Game.Add(slot, characterId);
    }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default) => Task.FromResult(IsOnline);

    public async Task<IReadOnlyList<LoadedFigure>> GetFiguresAsync(CancellationToken cancellationToken = default)
    {
        await AnswerAsync(canFail: false);
        Game.CatchUp();
        return [.. _figures.Values];
    }

    public async Task PlaceAsync(string skyFilePath, int slot, CancellationToken cancellationToken = default)
    {
        await AnswerAsync();
        if (_figures.ContainsKey(slot))
            throw new VirtualPortalException("no free slot");

        var (characterId, variant) = FakeFigureStore.Parse(skyFilePath);
        Load(slot, characterId, variant);
        OpenFiles.Add(slot, skyFilePath);
    }

    public async Task RemoveAsync(int slot, CancellationToken cancellationToken = default)
    {
        await AnswerAsync();
        if (!_figures.Remove(slot, out var removed))
            throw new VirtualPortalException("slot empty");
        OpenFiles.Remove(slot);
        Game.Remove(slot, removed.CharacterId);
    }

    private async Task AnswerAsync(bool canFail = true)
    {
        await Task.Delay(Delay);
        if (!IsOnline)
            throw new VirtualPortalException("offline");
        if (!canFail || NextFailure is not { } failure)
            return;

        NextFailure = null;
        throw new VirtualPortalException(failure);
    }
}
