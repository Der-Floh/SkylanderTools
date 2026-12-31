using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a Creation Crystal (CYOS / Imaginators) `.sky` save file.</summary>
public sealed partial class CreationCrystalFile : SkyFile
{
    /// <summary>The most characters a nickname can have.</summary>
    public const int MaxNicknameLength = 32;

    /// <summary>Total experience earned.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Level))]
    public partial uint Experience { get; set; }

    /// <summary>Money currently held.</summary>
    [ObservableProperty]
    public partial ushort Money { get; set; }

    /// <summary>Cumulative time spent on the portal, in seconds.</summary>
    [ObservableProperty]
    public partial uint CumulativeSeconds { get; set; }

    /// <summary>The Imaginator's element (not stored on the Creation Crystal itself).</summary>
    [ObservableProperty]
    public partial byte Element { get; set; }

    /// <summary>The Imaginator's custom nickname, if set.</summary>
    [ObservableProperty]
    public partial string? Nickname { get; set; }

    /// <summary>When this figure was last placed on the portal, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastPlaced { get; set; }

    /// <summary>When this figure was last reset, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastReset { get; set; }

    /// <summary>The parts, colours, powers and sounds of the Imaginator.</summary>
    public CyosAppearance Appearance { get; private set; } = new();

    /// <summary>The element that the Imaginator plays with: that of the crystal, or else the stored one.</summary>
    public SkylanderElement? EffectiveElement => Entry?.Element ?? ParseStoredElement();

    /// <summary>The level corresponding to <see cref="Experience"/>.</summary>
    public int Level => ImaginatorLevels.GetLevel(Experience);

    /// <summary>Whether there is an Imaginator inside. On a new Creation Crystal, not a single part is chosen.</summary>
    public bool HasImaginator => !string.IsNullOrWhiteSpace(Nickname) || Appearance.Values.Any(value => value != 0);

    internal CreationCrystalFile(byte[] rawData) : base(rawData) { }

    /// <inheritdoc/>
    public override SkyFile Clone()
    {
        var clone = (CreationCrystalFile)base.Clone();
        clone.Appearance = Appearance.Clone();
        return clone;
    }

    private SkylanderElement? ParseStoredElement()
        => Enum.TryParse<SkylanderElement>(((ImaginatorElement)Element).ToString(), out var element) && Enum.IsDefined(element) ? element : null;
}
