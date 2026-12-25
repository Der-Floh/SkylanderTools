namespace SkylanderTools.Common.Edit.Format;

/// <summary>How one kind of figure lays out its save data.</summary>
/// <param name="MainLength">How many bytes of the main region are ever edited.</param>
/// <param name="ContentLength">How many bytes the content checksum covers. On traps, that includes the last
/// block of the copy, which is never edited.</param>
/// <param name="ContentPadding">How many zeros the content checksum appends to those bytes.</param>
/// <param name="HasExtension">Whether the figure also has the extension region that Giants introduced.</param>
internal sealed record SaveLayout(int MainLength, int ContentLength, int ContentPadding, bool HasExtension)
{
    /// <summary>The layout of Skylanders and vehicles.</summary>
    public static SaveLayout Figure { get; } = new(0x70, ContentLength: 0x30, ContentPadding: 0xE0, HasExtension: true);

    /// <summary>The layout of traps.</summary>
    public static SaveLayout Trap { get; } = new(0x140, ContentLength: 0x110, ContentPadding: 0, HasExtension: false);

    /// <summary>The layout of Creation Crystals and other Imaginators.</summary>
    public static SaveLayout CreationCrystal { get; } = new(0x140, ContentLength: 0x100, ContentPadding: 0, HasExtension: false);
}
