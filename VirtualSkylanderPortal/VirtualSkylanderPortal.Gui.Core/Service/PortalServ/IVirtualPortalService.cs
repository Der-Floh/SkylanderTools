using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.Gui.Core.Service.PortalServ;

/// <summary>What is on the virtual portal.</summary>
/// <param name="PortalName">The name of the program that emulates the portal.</param>
/// <param name="Figures">The figures on the slots that the app uses.</param>
public sealed record PortalState(string PortalName, IReadOnlyList<LoadedFigure> Figures);

/// <summary>Moves figures onto and off the virtual portal that is available. Requests run one after another
/// in the order they were made, and each one returns what is on the portal afterwards. They fail with a
/// <see cref="VirtualPortalException"/> if no portal is available or if it refuses the request.</summary>
public interface IVirtualPortalService
{
    /// <summary>How many slots the app uses. Figures on further slots are left alone.</summary>
    int SlotCount { get; }

    /// <summary>Asks what is on the portal.</summary>
    Task<PortalState> GetStateAsync();

    /// <summary>Places a figure on the first free slot. Does nothing if it is already on the portal.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    Task<PortalState> AddAsync(SkyObjectEntry entry);

    /// <summary>Places a figure on a certain slot, replacing the figure there. A figure that is already on
    /// another slot is moved, unless it was loaded from a file that doesn't belong to the app.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    /// <param name="slot">The zero-based slot.</param>
    Task<PortalState> PlaceAsync(SkyObjectEntry entry, int slot);

    /// <summary>Removes a figure that is on the portal, or adds it if it isn't.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    Task<PortalState> ToggleAsync(SkyObjectEntry entry);

    /// <summary>Removes the figure from a slot, if there is one.</summary>
    /// <param name="slot">The zero-based slot.</param>
    Task<PortalState> RemoveAsync(int slot);

    /// <summary>Removes the figures of one game that the app has placed. Figures that were loaded from other
    /// files are left alone.</summary>
    /// <param name="game">The game the figures were made for.</param>
    Task<PortalState> RemoveGameAsync(SkylanderGame game);
}
