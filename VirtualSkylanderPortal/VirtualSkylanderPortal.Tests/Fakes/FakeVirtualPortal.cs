using System.Collections.Immutable;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>A portal in memory that follows the rules of RPCS3: a figure can only be placed on a free slot
/// and only be removed from an occupied one. Files that really exist are locked as long as they are loaded.</summary>
internal sealed class FakeVirtualPortal : IVirtualPortal, IDisposable
{
    public const int SlotCount = 8;

    private const int CharacterIdOffset = 0x10;
    private const int VariantOffset = 0x1C;

    // RPCS3 lets others read on Windows, and takes the only lock there is on Linux.
    private static readonly FileShare Sharing = OperatingSystem.IsWindows() ? FileShare.Read | FileShare.Delete : FileShare.None;

    private readonly Dictionary<int, FileStream> _lockedFiles = [];

    // Tests look at the figures while a request changes them on another thread.
    private ImmutableSortedDictionary<int, LoadedFigure> _figures = ImmutableSortedDictionary<int, LoadedFigure>.Empty;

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

    public static FileStream Lock(string path) => new(path, FileMode.Open, FileAccess.ReadWrite, Sharing);

    /// <summary>Creates a service that only knows this portal. It doesn't wait for a game to put halves together.</summary>
    /// <param name="store">The files that the app puts on the portal, or <see langword="null"/> for those in <see cref="Store"/>.</param>
    public VirtualPortalService CreateService(IVirtualFigureStore? store = null)
        => new(new VirtualPortalSelector([this]), store ?? Store, TestCatalog.Repository) { PairingTime = TimeSpan.Zero };

    public void Dispose()
    {
        foreach (var file in _lockedFiles.Values)
            file.Dispose();
    }

    /// <summary>Loads a figure like somebody does it in the emulator, from a file the app doesn't know.</summary>
    public void Load(int slot, ushort characterId, ushort variant)
    {
        _figures = _figures.Add(slot, new LoadedFigure(slot, characterId, variant));
        Game.Add(slot, characterId);
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(Delay, cancellationToken);
        return IsOnline;
    }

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

        var (characterId, variant) = File.Exists(skyFilePath) ? LoadFile(skyFilePath, slot) : FakeFigureStore.Parse(skyFilePath);
        Load(slot, characterId, variant);
        OpenFiles.Add(slot, skyFilePath);
    }

    public async Task RemoveAsync(int slot, CancellationToken cancellationToken = default)
    {
        await AnswerAsync();
        if (!_figures.TryGetValue(slot, out var removed))
            throw new VirtualPortalException("slot empty");
        _figures = _figures.Remove(slot);
        OpenFiles.Remove(slot);
        if (_lockedFiles.Remove(slot, out var file))
            await file.DisposeAsync();
        Game.Remove(slot, removed.CharacterId);
    }

    private (ushort CharacterId, ushort Variant) LoadFile(string path, int slot)
    {
        var file = Lock(path);
        _lockedFiles.Add(slot, file);
        var content = new byte[file.Length];
        file.ReadExactly(content);
        return (BitConverter.ToUInt16(content, CharacterIdOffset), BitConverter.ToUInt16(content, VariantOffset));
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
