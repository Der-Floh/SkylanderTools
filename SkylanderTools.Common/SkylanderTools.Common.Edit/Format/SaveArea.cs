using System.Text;

using SkylanderTools.Common.Core.Protocol;

namespace SkylanderTools.Common.Edit.Format;

/// <summary>One of the two copies of a figure's save data. Offsets are those of the format notes, which
/// count data bytes only and skip the sector trailers.</summary>
/// <param name="data">The figure's decrypted dump.</param>
/// <param name="firstBlock">The block the copy starts at.</param>
internal sealed class SaveArea(byte[] data, int firstBlock)
{
    private const int FirstCopy = 0x08;
    private const int SecondCopy = 0x24;

    private const int DataBytesPerSector = 0x30;
    private const int BytesPerSector = 0x40;
    private const int UInt24Size = 3;

    /// <summary>The first copy of the save data.</summary>
    public static SaveArea First(byte[] data) => new(data, FirstCopy);

    /// <summary>The second copy of the save data.</summary>
    public static SaveArea Second(byte[] data) => new(data, SecondCopy);

    /// <summary>The other copy in the same dump.</summary>
    public SaveArea OtherCopy => new(data, firstBlock == FirstCopy ? SecondCopy : FirstCopy);

    /// <summary>The same copy in another dump.</summary>
    public SaveArea In(byte[] otherData) => new(otherData, firstBlock);

    /// <summary>The save data byte at <paramref name="offset"/>.</summary>
    public byte this[int offset]
    {
        get => data[ToDumpOffset(offset)];
        set => data[ToDumpOffset(offset)] = value;
    }

    /// <summary>The tag block that holds the byte at <paramref name="offset"/>.</summary>
    public int BlockAt(int offset) => ToDumpOffset(offset) / MifareBlocks.Size;

    /// <summary>Copies <paramref name="length"/> bytes out of the area.</summary>
    public byte[] ReadBytes(int offset, int length)
    {
        var bytes = new byte[length];
        for (var i = 0; i < length; i++)
            bytes[i] = this[offset + i];
        return bytes;
    }

    /// <summary>Copies <paramref name="bytes"/> into the area.</summary>
    public void WriteBytes(int offset, byte[] bytes)
    {
        for (var i = 0; i < bytes.Length; i++)
            this[offset + i] = bytes[i];
    }

    /// <summary>Reads a 16-bit number.</summary>
    public ushort ReadUInt16(int offset) => (ushort)ReadNumber(offset, sizeof(ushort));

    /// <summary>Reads a 24-bit number.</summary>
    public uint ReadUInt24(int offset) => (uint)ReadNumber(offset, UInt24Size);

    /// <summary>Reads a 32-bit number.</summary>
    public uint ReadUInt32(int offset) => (uint)ReadNumber(offset, sizeof(uint));

    /// <summary>Reads a 64-bit number.</summary>
    public ulong ReadUInt64(int offset) => ReadNumber(offset, sizeof(ulong));

    /// <summary>Writes a 16-bit number.</summary>
    public void WriteUInt16(int offset, ushort value) => WriteNumber(offset, sizeof(ushort), value);

    /// <summary>Writes a 24-bit number.</summary>
    public void WriteUInt24(int offset, uint value) => WriteNumber(offset, UInt24Size, value);

    /// <summary>Writes a 32-bit number.</summary>
    public void WriteUInt32(int offset, uint value) => WriteNumber(offset, sizeof(uint), value);

    /// <summary>Writes a 64-bit number.</summary>
    public void WriteUInt64(int offset, ulong value) => WriteNumber(offset, sizeof(ulong), value);

    /// <summary>Reads a text up to its terminator, or <see langword="null"/> if it is empty.</summary>
    public string? ReadText(int offset, int byteLength, Encoding encoding)
    {
        var text = encoding.GetString(ReadBytes(offset, byteLength));
        var terminator = text.IndexOf('\0');
        return terminator switch
        {
            0 => null,
            < 0 => text,
            _ => text[..terminator],
        };
    }

    /// <summary>Writes a text and clears the rest of the field. An unchanged text is left alone, since games
    /// keep leftovers of older texts after the terminator.</summary>
    public void WriteText(int offset, int byteLength, Encoding encoding, string? value)
    {
        if (ReadText(offset, byteLength, encoding) == NullIfEmpty(value))
            return;

        var bytes = new byte[byteLength];
        var encoded = encoding.GetBytes(value ?? string.Empty);
        Array.Copy(encoded, bytes, Math.Min(encoded.Length, byteLength));
        WriteBytes(offset, bytes);
    }

    /// <summary>Reads a minute-precise timestamp, or <see langword="null"/> if it isn't a real date.</summary>
    public DateTime? ReadTimestamp(int offset)
    {
        int minute = this[offset], hour = this[offset + 1], day = this[offset + 2], month = this[offset + 3];
        int year = ReadUInt16(offset + 4);

        var isDate = year is >= 1 and <= 9999 && month is >= 1 and <= 12
            && day >= 1 && day <= DateTime.DaysInMonth(year, month);
        return isDate && hour < 24 && minute < 60
            ? new DateTime(year, month, day, hour, minute, 0)
            : null;
    }

    /// <summary>Writes a minute-precise timestamp. An unchanged one is left alone, so values that aren't a
    /// real date survive.</summary>
    public void WriteTimestamp(int offset, DateTime? value)
    {
        if (ReadTimestamp(offset) == value)
            return;

        this[offset] = (byte)(value?.Minute ?? 0);
        this[offset + 1] = (byte)(value?.Hour ?? 0);
        this[offset + 2] = (byte)(value?.Day ?? 0);
        this[offset + 3] = (byte)(value?.Month ?? 0);
        WriteUInt16(offset + 4, (ushort)(value?.Year ?? 0));
    }

    private int ToDumpOffset(int offset)
        => (firstBlock * MifareBlocks.Size) + (offset / DataBytesPerSector * BytesPerSector) + (offset % DataBytesPerSector);

    private ulong ReadNumber(int offset, int size)
    {
        var value = 0UL;
        for (var i = size - 1; i >= 0; i--)
            value = (value << 8) | this[offset + i];
        return value;
    }

    private void WriteNumber(int offset, int size, ulong value)
    {
        for (var i = 0; i < size; i++)
            this[offset + i] = (byte)(value >> (8 * i));
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
