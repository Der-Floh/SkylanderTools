using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Gui.Core.Display;

/// <summary>Resolves the name to show for a figure in the UI: the base name everywhere, except in
/// Spyro's Adventure, where variant tags (e.g. "Legendary") don't apply and the full display name
/// is shown instead.</summary>
public static class FigureNameResolver
{
    /// <summary>Returns the UI name for <paramref name="entry"/>, or <see langword="null"/> if it's null.</summary>
    public static string? Resolve(SkyObjectEntry? entry)
        => entry is null
            ? null
            : entry.Game == SkylanderGame.SpyrosAdventure ? entry.DisplayName : entry.BaseName;
}
