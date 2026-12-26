namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>The files of an icon: its outlined form, and the filled form it takes while its control is active, if it has one.</summary>
public sealed class SvgIconSource
{
    public string Outlined { get; set; } = string.Empty;
    public string? Filled { get; set; }

    public override string ToString() => Outlined;
}
