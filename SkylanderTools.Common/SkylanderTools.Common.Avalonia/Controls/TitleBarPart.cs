namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>How a child of a <see cref="TitleBarPanel"/> takes its room.</summary>
public enum TitleBarPart
{
    /// <summary>Laid out from the left, in order, with the room it needs.</summary>
    Content,

    /// <summary>Laid out in order like content, but takes all the room the other children leave.</summary>
    Fill,

    /// <summary>Laid out at the right end, in order.</summary>
    Trailing,
}
