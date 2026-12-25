using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.RPCS3;

/// <summary>Feeds figures to RPCS3's built-in Skylanders portal server.</summary>
public sealed class Rpcs3VirtualPortal : IVirtualPortal
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(3);

    // A running game goes through all changes of a slot one by one, and RPCS3 reports the one it has reached.
    // A figure that is replaced too quickly would be reported as missing until the game has caught up.
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(200);

    private readonly ConcurrentDictionary<int, Stopwatch> _timeSinceChange = new();
    private readonly Rpcs3Client _client;

    /// <summary>Creates a client for the server's default address.</summary>
    public Rpcs3VirtualPortal() : this(Rpcs3EndPoint.Default, DefaultTimeout) { }

    internal Rpcs3VirtualPortal(EndPoint endPoint, TimeSpan timeout) => _client = new Rpcs3Client(endPoint, timeout);

    /// <inheritdoc/>
    public string Name => "RPCS3";

    /// <inheritdoc/>
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.SendAsync("status", cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (VirtualPortalException)
        {
            return false;
        }
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<LoadedFigure>> GetFiguresAsync(CancellationToken cancellationToken = default)
    {
        var lines = await _client.SendAsync("status", cancellationToken).ConfigureAwait(false);
        return [.. lines.Select(ParseSlot).OfType<LoadedFigure>()];
    }

    /// <inheritdoc/>
    public Task PlaceAsync(string skyFilePath, int slot, CancellationToken cancellationToken = default)
        => ChangeSlotAsync(slot, $"load {slot} {skyFilePath}", cancellationToken);

    /// <inheritdoc/>
    public Task RemoveAsync(int slot, CancellationToken cancellationToken = default)
        => ChangeSlotAsync(slot, $"remove {slot}", cancellationToken);

    private async Task ChangeSlotAsync(int slot, string command, CancellationToken cancellationToken)
    {
        if (_timeSinceChange.TryGetValue(slot, out var timeSinceChange) && SettleTime - timeSinceChange.Elapsed is { Ticks: > 0 } remaining)
            await Task.Delay(remaining, cancellationToken).ConfigureAwait(false);

        await _client.SendAsync(command, cancellationToken).ConfigureAwait(false);
        _timeSinceChange[slot] = Stopwatch.StartNew();
    }

    // A slot in use is reported as "slot<number> loaded <character id> <variant id>".
    private static LoadedFigure? ParseSlot(string line)
        => line.Split(' ') is [var slot, "loaded", var characterId, var variant] && slot.StartsWith("slot", StringComparison.Ordinal)
            ? new LoadedFigure(
                int.Parse(slot["slot".Length..], CultureInfo.InvariantCulture),
                ushort.Parse(characterId, CultureInfo.InvariantCulture),
                ushort.Parse(variant, CultureInfo.InvariantCulture))
            : null;
}
