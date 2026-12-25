namespace VirtualSkylanderPortal.Core;

/// <inheritdoc cref="IVirtualPortalSelector"/>
/// <summary>Creates a selector over every registered portal, tried in the order of their registration.</summary>
/// <param name="portals">The registered portals.</param>
public sealed class VirtualPortalSelector(IEnumerable<IVirtualPortal> portals) : IVirtualPortalSelector
{
    private readonly IReadOnlyList<IVirtualPortal> _portals = [.. portals];
    private IVirtualPortal? _lastUsed;

    /// <inheritdoc/>
    public async Task<IVirtualPortal?> SelectAsync(CancellationToken cancellationToken = default)
    {
        foreach (var portal in _portals.OrderByDescending(portal => portal == _lastUsed))
        {
            if (await portal.IsAvailableAsync(cancellationToken).ConfigureAwait(false))
                return _lastUsed = portal;
        }
        return _lastUsed = null;
    }
}
