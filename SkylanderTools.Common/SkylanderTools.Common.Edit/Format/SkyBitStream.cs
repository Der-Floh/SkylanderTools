namespace SkylanderTools.Common.Edit.Format;

/// <summary>Reads little-endian, LSB-first bit fields one after another from a byte buffer.</summary>
internal sealed class SkyBitReader(byte[] buffer)
{
    private int _bitPosition;

    /// <summary>Reads the next <paramref name="bitCount"/> bits (0-31) as an unsigned value.</summary>
    public int Read(int bitCount)
    {
        var value = 0;
        for (var i = 0; i < bitCount; i++)
        {
            var bit = (buffer[_bitPosition >> 3] >> (_bitPosition & 7)) & 1;
            value |= bit << i;
            _bitPosition++;
        }
        return value;
    }

    /// <summary>Reads the next bit as a flag.</summary>
    public bool ReadFlag() => Read(1) != 0;
}

/// <summary>Writes little-endian, LSB-first bit fields one after another into a byte buffer - the inverse
/// of <see cref="SkyBitReader"/>. Bits behind the last field keep their value.</summary>
internal sealed class SkyBitWriter(byte[] buffer)
{
    private int _bitPosition;

    /// <summary>Writes the low <paramref name="bitCount"/> bits (0-31) of <paramref name="value"/>.</summary>
    public void Write(int value, int bitCount)
    {
        for (var i = 0; i < bitCount; i++)
        {
            var index = _bitPosition >> 3;
            var mask = 1 << (_bitPosition & 7);
            if (((value >> i) & 1) != 0)
                buffer[index] |= (byte)mask;
            else
                buffer[index] &= (byte)~mask;
            _bitPosition++;
        }
    }

    /// <summary>Writes a flag into the next bit.</summary>
    public void WriteFlag(bool value) => Write(value ? 1 : 0, 1);
}
