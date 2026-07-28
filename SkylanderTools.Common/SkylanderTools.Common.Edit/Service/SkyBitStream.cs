namespace SkylanderTools.Common.Edit.Service;

/// <summary>Reads little-endian, LSB-first bit fields sequentially from a byte buffer - the packing used
/// by the CYOS (Imaginators) appearance struct.</summary>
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
}

/// <summary>Writes little-endian, LSB-first bit fields sequentially into a byte buffer - the inverse of
/// <see cref="SkyBitReader"/>.</summary>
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
}
