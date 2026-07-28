namespace SkylanderTools.Editor.Gui.Core.Utilities;

/// <summary>Shared display formatting for figure stats reused across the per-type editor view models.</summary>
internal static class StatFormat
{
    /// <summary>Formats a played/reset timestamp, or "No Data" when unset.</summary>
    public static string Timestamp(DateTime? value)
        => value?.ToString("MMMM d, yyyy, h:mm tt") ?? "No Data";

    /// <summary>Formats a cumulative seconds count as h/m/s, or "No Data" when zero.</summary>
    public static string Duration(uint seconds)
        => seconds == 0 ? "No Data" : TimeSpan.FromSeconds(seconds).ToString(@"h\h\ mm\m\ ss\s");
}
