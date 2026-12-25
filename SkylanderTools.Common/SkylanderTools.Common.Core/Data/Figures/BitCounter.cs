namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Counts bits, for values that use one bit per purchased level or upgrade.</summary>
internal static class BitCounter
{
    /// <summary>The number of bits that are set in <paramref name="value"/>.</summary>
    public static int Count(uint value)
    {
        var count = 0;
        for (; value != 0; value &= value - 1)
            count++;
        return count;
    }
}
