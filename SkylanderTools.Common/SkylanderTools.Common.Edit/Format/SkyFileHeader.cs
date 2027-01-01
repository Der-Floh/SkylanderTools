using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Edit.Crypto;

namespace SkylanderTools.Common.Edit.Format;

/// <summary>Reads and writes the part of a `.sky` file that is never encrypted: the figure's identity and
/// the access bits of every sector.</summary>
internal static class SkyFileHeader
{
    /// <summary>Byte offset of the character id.</summary>
    public const int CharacterIdOffset = 0x10;

    /// <summary>Byte offset of the variant id.</summary>
    public const int VariantOffset = 0x1C;

    /// <summary>Byte offset of the header checksum.</summary>
    public const int ChecksumOffset = 0x1E;

    /// <summary>Byte offset of the access bits within a sector trailer.</summary>
    public const int AccessBitsOffset = 6;

    /// <summary>The access bits of the read-only first sector.</summary>
    public const uint HeaderAccessBits = 0x690F0F0F;

    /// <summary>The access bits of every sector that holds save data.</summary>
    public const uint DataAccessBits = 0x69080F7F;

    private const int SerialNumberOffset = 0x00;
    private const int FirstSectorTrailer = 3;

    /// <summary>Reads the character id.</summary>
    public static ushort ReadCharacterId(byte[] data) => ReadUInt16(data, CharacterIdOffset);

    /// <summary>Reads the variant id.</summary>
    public static ushort ReadVariant(byte[] data) => ReadUInt16(data, VariantOffset);

    /// <summary>Whether the stored header checksum matches the header.</summary>
    public static bool IsChecksumValid(byte[] data) => ReadUInt16(data, ChecksumOffset) == ComputeChecksum(data);

    /// <summary>Writes the identity and its checksum.</summary>
    public static void WriteIdentity(byte[] data, ushort characterId, ushort variant)
    {
        WriteUInt16(data, CharacterIdOffset, characterId);
        WriteUInt16(data, VariantOffset, variant);
        WriteUInt16(data, ChecksumOffset, ComputeChecksum(data));
    }

    /// <summary>Builds the dump of a brand-new figure, which holds nothing but its identity. A game sets up
    /// the save data itself when the figure is first placed on a portal.</summary>
    /// <param name="characterId">The figure's character id.</param>
    /// <param name="variant">The figure's variant id.</param>
    /// <param name="serialNumber">The figure's serial number, or <see langword="null"/> for the one that RPCS3 gives it.</param>
    public static byte[] BuildBlankDump(ushort characterId, ushort variant, ushort? serialNumber = null)
    {
        var data = new byte[SkyFile.FileSize];
        // Games ignore a figure without a serial number. RPCS3 derives it from the identity the same way.
        WriteUInt16(data, SerialNumberOffset, serialNumber ?? (ushort)((characterId | variant) + 1));
        WriteIdentity(data, characterId, variant);
        WriteAccessBits(data);
        return data;
    }

    private static void WriteAccessBits(byte[] data)
    {
        foreach (var trailer in Enumerable.Range(0, MifareBlocks.Count).Where(MifareBlocks.IsSectorTrailer))
        {
            var accessBits = trailer == FirstSectorTrailer ? HeaderAccessBits : DataAccessBits;
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan((trailer * MifareBlocks.Size) + AccessBitsOffset), accessBits);
        }
    }

    private static ushort ComputeChecksum(byte[] data) => Crc16.Compute(data.AsSpan(0, ChecksumOffset));

    private static ushort ReadUInt16(byte[] data, int offset)
        => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));

    private static void WriteUInt16(byte[] data, int offset, ushort value)
        => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), value);
}
