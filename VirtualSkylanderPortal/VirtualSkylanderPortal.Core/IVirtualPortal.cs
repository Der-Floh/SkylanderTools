namespace VirtualSkylanderPortal.Core;

/// <summary>A backend the app can feed virtual Skylander figures to (e.g. an emulator). Each
/// implementation is a self-contained "tool"; the app discovers them through DI, mirroring how the
/// editor discovers physical portal transports. Adding a backend is purely additive: register another
/// <see cref="IVirtualPortal"/> and the selector picks it up.</summary>
public interface IVirtualPortal : IDisposable
{
    /// <summary>Short human-readable backend name, e.g. <c>"RPCS3"</c>. Surfaced in logs/diagnostics.</summary>
    string Name { get; }

    /// <summary>Whether the backend is reachable right now (e.g. the emulator is running with portal
    /// emulation enabled).</summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    /// <summary>Places the figure at <paramref name="skyFilePath"/> (a 1024-byte <c>.sky</c> dump on
    /// disk) onto the given portal slot. Returns the slot the backend actually assigned, or a negative
    /// value if the backend rejected the request.</summary>
    Task<int> PlaceAsync(string skyFilePath, int slot, CancellationToken cancellationToken = default);

    /// <summary>Removes whatever figure occupies the given slot. Returns whether the backend accepted.</summary>
    Task<bool> RemoveAsync(int slot, CancellationToken cancellationToken = default);

    /// <summary>Removes every figure from the portal. Returns whether the backend accepted.</summary>
    Task<bool> ClearAsync(CancellationToken cancellationToken = default);
}
