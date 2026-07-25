using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Edit.Extensions;

namespace SkylanderTools.Editor.Gui.Core.Display;

/// <summary>Pre-formatted, display-ready strings for the figure header/summary panel.</summary>
/// <param name="DisplayName">The figure's name, or an "Unknown (ID …)" placeholder.</param>
/// <param name="IconPath">The figure artwork asset path, or <see langword="null"/> if none.</param>
/// <param name="ElementDisplay">The element name, or "N/A".</param>
/// <param name="ElementIconPath">The element badge asset path, or <see langword="null"/>.</param>
/// <param name="SeriesDisplay">The originating game's title, or "N/A".</param>
/// <param name="VariantDisplay">Comma-joined variant labels, or "None".</param>
/// <param name="FirstPlayedDisplay">The first-played timestamp, or "No Data".</param>
/// <param name="LastPlayedDisplay">The last-played timestamp, or "No Data".</param>
/// <param name="TimeOnPortalDisplay">Total time on portal formatted as h/m/s, or "No Data".</param>
/// <param name="IsChecksumWarningVisible">Whether the file's checksum is invalid.</param>
public sealed record FigureDisplayInfo(
    string DisplayName,
    string? IconPath,
    string ElementDisplay,
    string? ElementIconPath,
    string SeriesDisplay,
    string VariantDisplay,
    string FirstPlayedDisplay,
    string LastPlayedDisplay,
    string TimeOnPortalDisplay,
    bool IsChecksumWarningVisible);

/// <summary>Builds a <see cref="FigureDisplayInfo"/> from a catalog entry and a loaded figure file.</summary>
public static class FigureDisplayResolver
{
    /// <summary>Formats the figure's catalog + save data into display-ready strings.</summary>
    /// <param name="entry">The matched catalog entry, or <see langword="null"/> if unknown.</param>
    /// <param name="file">The loaded figure file.</param>
    public static FigureDisplayInfo Resolve(SkyObjectEntry? entry, SkylanderFile file) => new(
        DisplayName: entry?.DisplayName ?? $"Unknown (ID {file.CharacterId})",
        IconPath: SkyAssets.ResolveIconPath(entry),
        ElementDisplay: entry?.Element?.ToString() ?? "N/A",
        ElementIconPath: entry?.Element is { } element
            ? SkyAssets.ResolveElementIconPath(element)
            : null,
        SeriesDisplay: entry?.Game?.DisplayName ?? "N/A",
        VariantDisplay: entry?.Variants is { Count: > 0 } variants ? string.Join(", ", variants) : "None",
        FirstPlayedDisplay: file.FirstPlayed?.ToString("MMMM d, yyyy, h:mm tt") ?? "No Data",
        LastPlayedDisplay: file.LastPlayed?.ToString("MMMM d, yyyy, h:mm tt") ?? "No Data",
        TimeOnPortalDisplay: FormatTimeOnPortal(file.TimeOnPortalSeconds),
        IsChecksumWarningVisible: !file.IsChecksumValid);

    private static string FormatTimeOnPortal(ushort seconds)
        => seconds == 0 ? "No Data" : TimeSpan.FromSeconds(seconds).ToString(@"h\h\ mm\m\ ss\s");
}
