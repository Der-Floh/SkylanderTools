using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a Creation Crystal (CYOS / Imaginators) `.sky` save file.</summary>
public sealed partial class CreationCrystalFile : SkyFile
{
    /// <summary>Money currently held.</summary>
    [ObservableProperty]
    public partial ushort Money { get; set; }

    /// <summary>Cumulative time spent on the portal, in seconds.</summary>
    [ObservableProperty]
    public partial uint CumulativeSeconds { get; set; }

    /// <summary>The Imaginator's element (not stored on the Creation Crystal itself).</summary>
    [ObservableProperty]
    public partial byte Element { get; set; }

    /// <summary>The Imaginator's custom nickname, if set (up to 16 characters).</summary>
    [ObservableProperty]
    public partial string? Nickname { get; set; }

    /// <summary>When this figure was last placed on the portal, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastPlaced { get; set; }

    /// <summary>When this figure was last reset, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastReset { get; set; }

    /// <summary>The bit-packed appearance data (weapons, body parts, colors, battle class, sound).</summary>
    public CyosAppearance Appearance { get; private set; } = new();

    internal CreationCrystalFile(byte[] rawData) : base(rawData) { }

    /// <inheritdoc/>
    public override SkyFile Clone()
    {
        var clone = (CreationCrystalFile)base.Clone();
        clone.Appearance = Appearance.Clone();
        return clone;
    }
}
