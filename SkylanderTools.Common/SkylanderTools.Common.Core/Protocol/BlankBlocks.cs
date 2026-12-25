namespace SkylanderTools.Common.Core.Protocol;

/// <summary>The blocks of a dump that were never written. Games read such a block as zeros instead of
/// decrypting it, so it has to stay blank until it is really used.</summary>
/// <param name="Bits">One bit per block, set while the block is blank.</param>
internal readonly record struct BlankBlocks(ulong Bits)
{
    private static readonly byte[] ZeroBlock = new byte[MifareBlocks.Size];

    /// <summary>Finds every all-zero block of <paramref name="dump"/>.</summary>
    public static BlankBlocks Find(byte[] dump)
    {
        var blank = default(BlankBlocks);
        for (var block = 0; block < MifareBlocks.Count; block++)
            blank = blank.With(block, IsZero(dump, block));
        return blank;
    }

    /// <summary>Whether every byte of <paramref name="block"/> in <paramref name="dump"/> is zero.</summary>
    public static bool IsZero(byte[] dump, int block)
        => dump.AsSpan(block * MifareBlocks.Size, MifareBlocks.Size).SequenceEqual(ZeroBlock);

    /// <summary>Whether <paramref name="block"/> is blank.</summary>
    public bool Contains(int block) => (Bits & (1UL << block)) != 0;

    /// <summary>Returns a copy in which <paramref name="block"/> is marked as blank or in use.</summary>
    public BlankBlocks With(int block, bool isBlank)
        => new(isBlank ? Bits | (1UL << block) : Bits & ~(1UL << block));
}
