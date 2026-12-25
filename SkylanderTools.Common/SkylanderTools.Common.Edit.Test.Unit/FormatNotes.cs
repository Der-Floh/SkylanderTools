namespace SkylanderTools.Common.Edit.Tests;

/// The rules of the format notes, written down a second time so the tests don't rely on the code they check.
internal static class FormatNotes
{
    internal const int FirstAreaBlock = 0x08;
    internal const int SecondAreaBlock = 0x24;

    /// The bytes at an offset of the notes, which count data blocks only.
    internal static byte[] ReadBytes(byte[] decrypted, int areaBlock, int offset, int length)
        => [.. Enumerable.Range(areaBlock, 64 - areaBlock)
            .Where(block => block % 4 != 3)
            .SelectMany(block => decrypted.Skip(block * 16).Take(16))
            .Skip(offset)
            .Take(length)];

    internal static ushort ReadUInt16(byte[] decrypted, int areaBlock, int offset)
        => BitConverter.ToUInt16(ReadBytes(decrypted, areaBlock, offset, 2));

    internal static bool HasValidMainChecksums(byte[] decrypted, int areaBlock, int contentLength, int padding)
        => ReadUInt16(decrypted, areaBlock, 0x0A) == Checksum([.. ReadBytes(decrypted, areaBlock, 0x40, contentLength), .. new byte[padding]])
            && ReadUInt16(decrypted, areaBlock, 0x0C) == Checksum(ReadBytes(decrypted, areaBlock, 0x10, 0x30))
            && ReadUInt16(decrypted, areaBlock, 0x0E) == Checksum([.. ReadBytes(decrypted, areaBlock, 0x00, 14), 0x05, 0x00]);

    internal static bool HasValidExtensionChecksum(byte[] decrypted, int areaBlock)
        => ReadUInt16(decrypted, areaBlock, 0x70) == Checksum([0x06, 0x01, .. ReadBytes(decrypted, areaBlock, 0x72, 0x3E)]);

    private static ushort Checksum(byte[] data)
    {
        var crc = 0xFFFF;
        foreach (var bit in data.SelectMany(value => Enumerable.Range(0, 8).Select(i => (value >> (7 - i)) & 1)))
            crc = ((crc << 1) & 0xFFFF) ^ (((crc >> 15) ^ bit) != 0 ? 0x1021 : 0);
        return (ushort)crc;
    }
}
