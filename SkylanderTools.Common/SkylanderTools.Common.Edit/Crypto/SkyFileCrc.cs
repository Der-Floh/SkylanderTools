using System.Buffers.Binary;

namespace SkylanderTools.Common.Edit.Crypto;

/// <summary>CRC16-CCITT checksum computation and verification for `.sky` file headers and NFC sections.</summary>
internal static class SkyFileCrc
{
    private static readonly ushort[] Table = BuildTable();

    // Standard CRC16-CCITT (polynomial 0x1021) lookup table.
    private static ushort[] BuildTable()
    {
        var table = new ushort[256];
        for (var i = 0; i < 256; i++)
        {
            var crc = (ushort)(i << 8);
            for (var j = 0; j < 8; j++)
            {
                crc = (ushort)((crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1);
            }
            table[i] = crc;
        }
        return table;
    }

    /// <summary>Computes the CRC16-CCITT checksum of a byte span.</summary>
    /// <param name="data">The data to checksum.</param>
    internal static ushort Compute(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (var b in data)
        {
            var idx = (crc >> 8) ^ b;
            crc = (ushort)(((crc << 8) & 0xFFFF) ^ Table[idx]);
        }
        return crc;
    }

    /// <summary>Computes the header checksum, covering the first 0x1E bytes of the file.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    internal static ushort ComputeHeader(byte[] data)
        => Compute(data.AsSpan(0, 0x1E));

    /// <summary>Checks whether the stored header checksum matches the recomputed value.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    internal static bool VerifyHeader(byte[] data)
        => ComputeHeader(data) == BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x1E));

    /// <summary>Checks whether all four stored NFC section checksums match their recomputed values.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    /// <param name="sectionBase">The offset of the active NFC section (see <see cref="SkylanderTools.Common.Edit.Service.SkyFileLayout"/>).</param>
    /// <param name="type4Base">The offset of the type-4 checksum block (see <see cref="SkylanderTools.Common.Edit.Service.SkyFileLayout"/>).</param>
    internal static bool VerifyNfcChecksums(byte[] data, int sectionBase, int type4Base)
        => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 10)) == ComputeType3(data, sectionBase)
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 12)) == ComputeType2(data, sectionBase)
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 14)) == ComputeType1(data, sectionBase)
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(type4Base - 2)) == ComputeType4(data, type4Base);

    /// <summary>Recomputes and writes all four NFC section checksums in place.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    /// <param name="sectionBase">The offset of the active NFC section (see <see cref="SkylanderTools.Common.Edit.Service.SkyFileLayout"/>).</param>
    /// <param name="type4Base">The offset of the type-4 checksum block (see <see cref="SkylanderTools.Common.Edit.Service.SkyFileLayout"/>).</param>
    internal static void UpdateNfcChecksums(byte[] data, int sectionBase, int type4Base)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 10), ComputeType3(data, sectionBase));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 12), ComputeType2(data, sectionBase));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 14), ComputeType1(data, sectionBase));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base - 2), ComputeType4(data, type4Base));
    }

    /// <summary>Recomputes and writes a trap's three checksums (Type1, Type2, and the villain-cache
    /// checksum) in place. Traps use a distinct 0x0A-slot region (the full 0x110-byte cache) and have no
    /// type-4 checksum, so they don't share <see cref="UpdateNfcChecksums"/>.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    /// <param name="sectionBase">The offset of the active NFC section.</param>
    internal static void UpdateTrapChecksums(byte[] data, int sectionBase)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 10), ComputeTrapCache(data, sectionBase));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 12), ComputeType2(data, sectionBase));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 14), ComputeType1(data, sectionBase));
    }

    /// <summary>Whether a trap's three stored checksums match their recomputed values.</summary>
    internal static bool VerifyTrapChecksums(byte[] data, int sectionBase)
        => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 10)) == ComputeTrapCache(data, sectionBase)
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 12)) == ComputeType2(data, sectionBase)
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 14)) == ComputeType1(data, sectionBase);

    /// <summary>Recomputes and writes a Creation Crystal's three checksums (Type1, Type2, and the
    /// 0x100-byte CYOS-data checksum) in place. Creation Crystals have no type-4 checksum.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    /// <param name="sectionBase">The offset of the active NFC section.</param>
    internal static void UpdateCyosChecksums(byte[] data, int sectionBase)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 10), ComputeCyos(data, sectionBase));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 12), ComputeType2(data, sectionBase));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + 14), ComputeType1(data, sectionBase));
    }

    /// <summary>Whether a Creation Crystal's three stored checksums match their recomputed values.</summary>
    internal static bool VerifyCyosChecksums(byte[] data, int sectionBase)
        => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 10)) == ComputeCyos(data, sectionBase)
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 12)) == ComputeType2(data, sectionBase)
        && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + 14)) == ComputeType1(data, sectionBase);

    // The trap villain cache is 0x110 bytes; the CYOS data checksum covers 0x100 bytes. Both start at the
    // active section's block 0x0D (five blocks in) and skip the sector trailer every fourth block.
    private static ushort ComputeTrapCache(byte[] data, int sectionBase)
        => ComputeDataRegionCrc(data, sectionBase, 0x110);

    private static ushort ComputeCyos(byte[] data, int sectionBase)
        => ComputeDataRegionCrc(data, sectionBase, 0x100);

    private static ushort ComputeDataRegionCrc(byte[] data, int sectionBase, int byteCount)
    {
        const int mifareBlockSize = 16;
        var block = sectionBase / mifareBlockSize + 5;
        var buf = new byte[byteCount];
        var written = 0;
        while (written < byteCount)
        {
            if ((block - 3) % 4 != 0) // skip sector trailers
            {
                data.AsSpan(block * mifareBlockSize, mifareBlockSize).CopyTo(buf.AsSpan(written));
                written += mifareBlockSize;
            }
            block++;
        }
        return Compute(buf);
    }

    // Covers the section's first 16 bytes, with the checksum bytes zeroed and a 0x05 marker in their place.
    private static ushort ComputeType1(byte[] data, int sectionBase)
    {
        var buf = new byte[16];
        data.AsSpan(sectionBase, 16).CopyTo(buf);
        buf[14] = 0x05;
        buf[15] = 0x00;
        return Compute(buf);
    }

    // Skips a 16-byte gap partway through (the "a += 16" jump at i==32) - matches the real format.
    private static ushort ComputeType2(byte[] data, int sectionBase)
    {
        var chksum2 = sectionBase + 16;
        var buf = new byte[48];
        var a = 0;
        for (var i = 0; i < 47; i++)
        {
            if (i == 32)
                a += 16;
            buf[i] = data[chksum2 + a];
            a++;
        }
        return Compute(buf);
    }

    private static ushort ComputeType3(byte[] data, int sectionBase)
    {
        var chksum3 = sectionBase + 80;
        var buf = new byte[272];
        var a = 0;
        for (var i = 0; i < 47; i++)
        {
            if (i == 32)
                a += 16;
            buf[i] = data[chksum3 + a];
            a++;
        }
        return Compute(buf);
    }

    // Same gap-skip shape as Type2/Type3 (at i==30), XORed with the real tool's 0xE953 constant.
    private static ushort ComputeType4(byte[] data, int type4Base)
    {
        var buf = new byte[62];
        var a = 0;
        for (var i = 0; i < 61; i++)
        {
            if (i == 30)
                a += 16;
            buf[i] = data[type4Base + a];
            a++;
        }
        return (ushort)(Compute(buf) ^ 0xE953);
    }
}
