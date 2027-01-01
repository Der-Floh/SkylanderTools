using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.Service.PortalServ;

/// <summary>What is on the virtual portal.</summary>
/// <param name="PortalName">The name of the program that emulates the portal.</param>
/// <param name="Figures">The figures on the places that the app uses.</param>
public sealed record PortalState(string PortalName, IReadOnlyList<PlacedFigure> Figures);

/// <summary>Moves figures onto and off the virtual portal that is available. A figure consists of one chip, or of both halves of a SWAP Force
/// figure. Requests run one after another in the order they were made, and each one returns what is on the portal afterwards. They fail with a
/// <see cref="VirtualPortalException"/> if no portal is available or if it refuses the request.</summary>
public interface IVirtualPortalService
{
    /// <summary>How many figures fit on the portal.</summary>
    int PlaceCount { get; }

    /// <summary>Asks what is on the portal.</summary>
    Task<PortalState> GetStateAsync();

    /// <summary>Puts a figure on the first free place. Does nothing if any part of it is already on the portal.</summary>
    /// <param name="chips">The catalog entries of the figure's chips.</param>
    Task<PortalState> AddAsync(params IReadOnlyList<SkyObjectEntry> chips);

    /// <summary>Puts a figure on a certain place, replacing the figure there. Figures on other places that a part of it is in use for are taken off,
    /// unless they were loaded from files that don't belong to the app.</summary>
    /// <param name="place">The zero-based place.</param>
    /// <param name="chips">The catalog entries of the figure's chips.</param>
    Task<PortalState> PlaceAsync(int place, params IReadOnlyList<SkyObjectEntry> chips);

    /// <summary>Takes a figure off the portal, or adds it if no part of it is there.</summary>
    /// <param name="chips">The catalog entries of the figure's chips. The figure with the first of them is taken off.</param>
    Task<PortalState> ToggleAsync(params IReadOnlyList<SkyObjectEntry> chips);

    /// <summary>Swaps a half of the SWAP Force figure on a place, or adds it if it is missing. A figure that is using the half gets the old one for it, or
    /// is taken off if there is none.</summary>
    /// <param name="place">The zero-based place.</param>
    /// <param name="half">The new half.</param>
    Task<PortalState> SwapAsync(int place, SkylanderEntry half);

    /// <summary>Takes the figure on a place off the portal, if there is one.</summary>
    /// <param name="place">The zero-based place.</param>
    Task<PortalState> RemoveAsync(int place);

    /// <summary>Removes the figures of some games that the app has placed. Figures that were loaded from other files are left alone.</summary>
    /// <param name="games">The games the figures were made for.</param>
    Task<PortalState> RemoveGamesAsync(IReadOnlyCollection<SkylanderGame> games);
}
