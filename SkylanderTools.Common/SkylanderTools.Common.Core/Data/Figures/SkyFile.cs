using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Extensions;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Base in-memory model for a deserialized `.sky` save file, backed by its raw byte buffer.</summary>
public partial class SkyFile : ObservableObject, ICloneable
{
    /// <summary>The fixed size, in bytes, of every `.sky` file.</summary>
    public const int FileSize = 1024;

    /// <summary>The physical NFC character id read from the file.</summary>
    [ObservableProperty]
    public partial ushort CharacterId { get; set; }

    /// <summary>The variant id read from the file.</summary>
    [ObservableProperty]
    public partial ushort Variant { get; set; }

    /// <summary>The catalog entry matching this file's <see cref="CharacterId"/>/<see cref="Variant"/>, if found.</summary>
    [ObservableProperty]
    public partial SkyObjectEntry? Entry { get; set; }

    /// <summary>The catalog group (all variants sharing this file's physical id), if found.</summary>
    [ObservableProperty]
    public partial SkyObject? Group { get; set; }

    /// <summary>How this figure exists in the real world, taken from its catalog <see cref="Entry"/> (defaults to <see cref="SkyExistence.Physical"/> when unmatched).</summary>
    public SkyExistence Existence => Entry?.Existence ?? SkyExistence.Physical;

    /// <summary>Whether this figure can be placed on a portal and played.</summary>
    public bool IsPlayable => Existence.IsPlayable;

    /// <summary>The figure's web code, derived from its identity bytes, or "N/A" if unset.</summary>
    public string WebCode => ComputeWebCode(RawData);

    /// <summary>The tag's error byte. A non-zero value marks the figure as unsupported and some games
    /// will reject it (see the spec's "Error byte" section).</summary>
    public byte ErrorByte => RawData[ErrorByteOffset];

    /// <summary>Whether the tag's error byte marks the figure as game-supported (it must be zero).</summary>
    public bool IsSupported => ErrorByte == 0;

    /// <summary>The file's raw, exactly-<see cref="FileSize"/>-byte buffer.</summary>
    internal byte[] RawData { get; private set; }

    private const int ErrorByteOffset = 0x13;

    /// <summary>Wraps a raw byte buffer, which must be exactly <see cref="FileSize"/> bytes.</summary>
    /// <param name="rawData">The file's raw byte buffer.</param>
    protected internal SkyFile(byte[] rawData)
    {
        if (rawData.Length != FileSize)
            throw new ArgumentException($"Sky file must be exactly {FileSize} bytes.", nameof(rawData));
        RawData = rawData;
    }

    private static readonly string[] WebCodeAlphabet =
        ["2", "3", "4", "5", "6", "7", "8", "9", "B", "C", "D", "F", "G", "H", "J", "K", "L", "M", "N", "P", "Q", "R", "S", "T", "V", "W", "X", "Y", "Z"];

    private static string ComputeWebCode(byte[] data)
    {
        ulong total = 0;
        for (var i = 6; i >= 0; i--)
            total = (total << 8) | data[0x14 + i];

        var digits = new int[10];
        for (var i = 0; i < 10; i++)
        {
            digits[i] = (int)(total % 29);
            total /= 29;
        }

        var code = $"{WebCodeAlphabet[digits[9]]}{WebCodeAlphabet[digits[8]]}{WebCodeAlphabet[digits[7]]}{WebCodeAlphabet[digits[6]]}{WebCodeAlphabet[digits[5]]}" +
                   $"-{WebCodeAlphabet[digits[4]]}{WebCodeAlphabet[digits[3]]}{WebCodeAlphabet[digits[2]]}{WebCodeAlphabet[digits[1]]}{WebCodeAlphabet[digits[0]]}";

        return code == "22222-22222" ? "N/A" : code;
    }

    /// <summary>Creates a copy of this file, independent of the original's <see cref="RawData"/> buffer.</summary>
    /// <remarks>
    /// Uses <see cref="object.MemberwiseClone"/>, which shares reference-type fields by default.
    /// <see cref="RawData"/> is deep-copied here because it's owned, mutable state; <see cref="Entry"/>
    /// and <see cref="Group"/> are intentionally left shared — they're catalog lookups, not data
    /// this file owns. A future property that adds another owned, mutable reference type needs the
    /// same deep-copy treatment as <see cref="RawData"/>.
    /// </remarks>
    public virtual SkyFile Clone()
    {
        var clone = (SkyFile)MemberwiseClone();
        clone.RawData = (byte[])RawData.Clone();
        return clone;
    }

    object ICloneable.Clone() => Clone();
}
