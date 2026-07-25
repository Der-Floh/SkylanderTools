namespace SkylanderTools.Common.Edit.Extensions;

/// <summary>Extension helpers for raw byte arrays.</summary>
public static class ByteExtensions
{
    /// <summary>Copies a sub-range of a byte array into a new array.</summary>
    /// <param name="source">The array to slice.</param>
    /// <param name="offset">The zero-based start index of the range.</param>
    /// <param name="length">The number of bytes to copy.</param>
    /// <returns>A new array containing the requested bytes.</returns>
    public static byte[] Slice(this byte[] source, int offset, int length)
    {
        if (source is null)
            throw new ArgumentNullException(nameof(source));

        if (offset < 0 || length < 0 || offset + length > source.Length)
            throw new ArgumentOutOfRangeException(nameof(offset), "offset/length fall outside the source array.");

        var result = new byte[length];
        Array.Copy(source, offset, result, 0, length);
        return result;
    }
}
