using System.Net.Sockets;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Gui.Core.Service.PortalServ;

/// <inheritdoc cref="IVirtualPortalService"/>
public sealed class VirtualPortalService : IVirtualPortalService, IDisposable
{
    private const string OfflineTitle = "RPCS3";
    private const string OfflineMessage = "RPCS3 is offline or portal emulation is not enabled.";

    private readonly VirtualPortalSelector _selector;
    private readonly IVirtualFigureStore _figureStore;
    private readonly INotificationService _notificationService;
    private readonly ILogger<VirtualPortalService> _logger;

    /// <summary>Creates the service over the registered virtual portal backends.</summary>
    public VirtualPortalService(
        IEnumerable<IVirtualPortal> targets,
        IVirtualFigureStore figureStore,
        INotificationService notificationService,
        ILogger<VirtualPortalService> logger)
    {
        _selector = new VirtualPortalSelector(targets);
        _figureStore = figureStore;
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task CheckConnectionAsync()
    {
        if (await IsAvailableAsync().ConfigureAwait(false))
            _notificationService.ShowSuccess(_selector.Name, "Connected to the virtual portal.");
        else
            _notificationService.ShowWarning(OfflineTitle, OfflineMessage);
    }

    /// <inheritdoc/>
    public async Task PlaceAsync(SkyObjectEntry entry, int slot)
    {
        await EnsureAvailableAsync().ConfigureAwait(false);

        var path = _figureStore.GetOrCreateFile(entry);
        try
        {
            var assigned = await _selector.PlaceAsync(path, slot).ConfigureAwait(false);
            if (assigned < 0)
                throw new InvalidOperationException("Could not place the figure - the virtual portal rejected the request.");
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            _logger.LogWarning(ex, "Place failed for slot {Slot} - portal offline", slot);
            throw new InvalidOperationException("Could not place the figure - RPCS3 is offline.", ex);
        }
    }

    /// <inheritdoc/>
    public async Task RemoveAsync(int slot)
    {
        await EnsureAvailableAsync().ConfigureAwait(false);
        try
        {
            if (!await _selector.RemoveAsync(slot).ConfigureAwait(false))
                throw new InvalidOperationException("Could not remove the figure - the virtual portal rejected the request.");
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            _logger.LogWarning(ex, "Remove failed for slot {Slot} - portal offline", slot);
            throw new InvalidOperationException("Could not remove the figure - RPCS3 is offline.", ex);
        }
    }

    /// <inheritdoc/>
    public async Task ClearAsync()
    {
        await EnsureAvailableAsync().ConfigureAwait(false);
        try
        {
            if (!await _selector.ClearAsync().ConfigureAwait(false))
                throw new InvalidOperationException("Could not clear the portal - the virtual portal rejected the request.");
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            _logger.LogWarning(ex, "Clear failed - portal offline");
            throw new InvalidOperationException("Could not clear the portal - RPCS3 is offline.", ex);
        }
    }

    private Task<bool> IsAvailableAsync() => _selector.IsAvailableAsync();

    private async Task EnsureAvailableAsync()
    {
        if (!await IsAvailableAsync().ConfigureAwait(false))
            throw new InvalidOperationException("No virtual portal is available. Is RPCS3 running with portal emulation enabled?");
    }

    /// <inheritdoc/>
    public void Dispose() => _selector.Dispose();
}
