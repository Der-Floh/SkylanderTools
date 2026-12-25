namespace VirtualSkylanderPortal.Core;

/// <summary>A program that emulates a Portal of Power and accepts figures from outside, e.g. an emulator.
/// Every implementation covers one program. Adding one is purely additive: register another
/// <see cref="IVirtualPortal"/> and the app finds it.</summary>
public interface IVirtualPortal
{
    /// <summary>The name of the program, e.g. <c>"RPCS3"</c>.</summary>
    string Name { get; }

    /// <summary>Whether the program is running and accepts figures.</summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    /// <summary>Asks which figures are on the portal right now.</summary>
    /// <exception cref="VirtualPortalException">The portal can't be reached or refused the request.</exception>
    Task<IReadOnlyList<LoadedFigure>> GetFiguresAsync(CancellationToken cancellationToken = default);

    /// <summary>Places a figure on a free slot. The program saves the figure's progress to the same file.</summary>
    /// <param name="skyFilePath">The absolute path of the figure's 1024-byte <c>.sky</c> file.</param>
    /// <param name="slot">The zero-based slot.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="VirtualPortalException">The portal can't be reached or refused the request.</exception>
    Task PlaceAsync(string skyFilePath, int slot, CancellationToken cancellationToken = default);

    /// <summary>Removes the figure from a slot.</summary>
    /// <param name="slot">The zero-based slot. There must be a figure on it.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="VirtualPortalException">The portal can't be reached or refused the request.</exception>
    Task RemoveAsync(int slot, CancellationToken cancellationToken = default);
}
