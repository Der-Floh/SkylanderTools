using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Gui.Core.Service.PortalServ;

/// <summary>App-facing orchestration over whatever <c>IVirtualPortal</c> backend is available: resolves
/// catalog entries to figure files, places/removes them, and reports connection state via notifications.</summary>
public interface IVirtualPortalService
{
    /// <summary>Checks whether a backend is reachable and shows a success/offline notification.</summary>
    Task CheckConnectionAsync();

    /// <summary>Generates <paramref name="entry"/>'s figure file and places it on the given slot.</summary>
    Task PlaceAsync(SkyObjectEntry entry, int slot);

    /// <summary>Removes whatever figure occupies the given slot.</summary>
    Task RemoveAsync(int slot);

    /// <summary>Removes every figure from the portal.</summary>
    Task ClearAsync();
}
