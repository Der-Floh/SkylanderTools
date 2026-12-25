namespace VirtualSkylanderPortal.Core;

/// <summary>Picks the virtual portal to use.</summary>
public interface IVirtualPortalSelector
{
    /// <summary>Finds a portal that is available, preferring the one that was used last.</summary>
    /// <returns>The portal, or <see langword="null"/> if none is available.</returns>
    Task<IVirtualPortal?> SelectAsync(CancellationToken cancellationToken = default);
}
