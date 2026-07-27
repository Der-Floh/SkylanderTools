namespace VirtualSkylanderPortal.Core;

/// <summary>Composes every registered <see cref="IVirtualPortal"/> and routes calls to the first one
/// that reports itself available, latching onto it. Mirrors the editor's transport selector so that
/// adding a backend needs no change here or in any caller.</summary>
/// <remarks>Creates a selector over the given candidate backends, tried in registration order.</remarks>
public sealed class VirtualPortalSelector(IEnumerable<IVirtualPortal> targets) : IVirtualPortal
{
    private readonly IReadOnlyList<IVirtualPortal> _targets = [.. targets];
    private IVirtualPortal? _active;

    /// <inheritdoc />
    public string Name => _active?.Name ?? "None";

    /// <inheritdoc />
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        if (_active is not null && await _active.IsAvailableAsync(cancellationToken).ConfigureAwait(false))
            return true;

        foreach (var target in _targets)
        {
            if (await target.IsAvailableAsync(cancellationToken).ConfigureAwait(false))
            {
                _active = target;
                return true;
            }
        }

        _active = null;
        return false;
    }

    /// <inheritdoc />
    public Task<int> PlaceAsync(string skyFilePath, int slot, CancellationToken cancellationToken = default)
        => Active.PlaceAsync(skyFilePath, slot, cancellationToken);

    /// <inheritdoc />
    public Task<bool> RemoveAsync(int slot, CancellationToken cancellationToken = default)
        => Active.RemoveAsync(slot, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ClearAsync(CancellationToken cancellationToken = default)
        => Active.ClearAsync(cancellationToken);

    private IVirtualPortal Active => _active
        ?? throw new InvalidOperationException("No virtual portal backend is available. Call IsAvailableAsync first.");

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var target in _targets)
            target.Dispose();
    }
}
