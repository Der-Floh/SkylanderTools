namespace SkylanderTools.Common.Avalonia.Data.Settings;

/// <summary>Where the virtual portal is shown, and how large. The size for the other spot is remembered as well.</summary>
/// <param name="IsBelow">Whether only the places are shown, in a row below the figures, instead of the whole portal beside them.</param>
/// <param name="Width">The width of the area beside the figures.</param>
/// <param name="PlaceSize">The size of a place below the figures.</param>
public sealed record PortalPlacement(bool IsBelow = false, double Width = 392, double PlaceSize = 90);
