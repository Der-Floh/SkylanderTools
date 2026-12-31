using System.Buffers.Binary;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Core.Protocol;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Base in-memory model for a deserialized `.sky` save file, backed by its raw byte buffer.</summary>
public partial class SkyFile : ObservableObject
{
    /// <summary>The fixed size, in bytes, of every `.sky` file.</summary>
    public const int FileSize = 1024;

    /// <summary>The extension of a file with such a buffer.</summary>
    public const string FileExtension = ".sky";

    /// <summary>The physical NFC character id read from the file.</summary>
    [ObservableProperty]
    public partial ushort CharacterId { get; set; }

    /// <summary>The variant id read from the file.</summary>
    [ObservableProperty]
    public partial ushort Variant { get; set; }

    /// <summary>The catalog entry matching this file's <see cref="CharacterId"/>/<see cref="Variant"/>, if found.</summary>
    [ObservableProperty]
    public partial SkyObjectEntry? Entry { get; set; }

    /// <summary>How this figure exists in the real world, taken from its catalog <see cref="Entry"/> (defaults to <see cref="SkyExistence.Normal"/> when unmatched).</summary>
    public SkyExistence Existence => Entry?.Existence ?? SkyExistence.Normal;

    /// <summary>Whether this figure can be placed on a portal and played.</summary>
    public bool IsPlayable => Existence.IsPlayable;

    /// <summary>The figure's web code, derived from its trading card id, or "N/A" if it has none.</summary>
    public string WebCode => ComputeWebCode(RawData);

    /// <summary>Whether the figure has a web code at all.</summary>
    public bool HasWebCode => WebCode != MissingWebCode;

    /// <summary>The tag's error byte. A non-zero value marks the figure as unsupported and some games
    /// will reject it (see the spec's "Error byte" section).</summary>
    public byte ErrorByte => RawData[ErrorByteOffset];

    /// <summary>Whether the tag's error byte marks the figure as game-supported (it must be zero).</summary>
    public bool IsSupported => ErrorByte == 0;

    /// <summary>The encoding this file was read in. Saving keeps it unless another one is asked for.</summary>
    public SkyFileFormat Format { get; internal set; } = SkyFileFormat.NFC;

    /// <summary>The file's raw, decrypted, exactly-<see cref="FileSize"/>-byte buffer.</summary>
    internal byte[] RawData { get; set; }

    /// <summary>The blocks of the original dump that were never written.</summary>
    internal BlankBlocks BlankBlocks { get; set; }

    private const int ErrorByteOffset = 0x13;
    private const int TradingCardIdOffset = 0x14;

    private const string WebCodeAlphabet = "23456789BCDFGHJKLMNPQRSTVWXYZ";
    private const int WebCodeLength = 10;
    private const ulong WebCodeCount = 420_707_233_300_201;
    private const string MissingWebCode = "N/A";

    /// <summary>Wraps a raw byte buffer, which must be exactly <see cref="FileSize"/> bytes.</summary>
    /// <param name="rawData">The file's raw byte buffer.</param>
    protected internal SkyFile(byte[] rawData)
    {
        if (rawData.Length != FileSize)
            throw new ArgumentException($"Sky file must be exactly {FileSize} bytes.", nameof(rawData));
        RawData = rawData;
        BlankBlocks = BlankBlocks.Find(rawData);
    }

    private static string ComputeWebCode(byte[] data)
    {
        var tradingCardId = BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(TradingCardIdOffset));
        if (tradingCardId is 0 or >= WebCodeCount)
            return MissingWebCode;

        var code = new char[WebCodeLength];
        for (var i = code.Length - 1; i >= 0; i--)
        {
            code[i] = WebCodeAlphabet[(int)(tradingCardId % (ulong)WebCodeAlphabet.Length)];
            tradingCardId /= (ulong)WebCodeAlphabet.Length;
        }
        return new string(code).Insert(WebCodeLength / 2, "-");
    }

    /// <summary>Creates a copy of this file, independent of the original's <see cref="RawData"/> buffer.</summary>
    public virtual SkyFile Clone()
    {
        var clone = (SkyFile)MemberwiseClone();
        clone.RawData = (byte[])RawData.Clone();
        return clone;
    }
}
