namespace SkylanderTools.Common.Core.Protocol;

/// <summary>The role of every 16-byte Mifare block on a figure, shared by the Edit (crypto) and Portal
/// (write) assemblies.</summary>
public static class MifareBlocks
{
    /// <summary>The size of one block, in bytes.</summary>
    public const int Size = 16;

    /// <summary>The number of blocks on a tag.</summary>
    public const int Count = 64;

    /// <summary>The block with the tag's serial number, which tells figures apart.</summary>
    public const int Identity = 0;

    private const int HeaderBlockCount = 8;
    private const int BlocksPerSector = 4;
    private const int LastBlockOfFirstArea = 34;
    private const int LastBlockOfSecondArea = 62;

    private static readonly int[] ExtensionHeaders = [0x11, 0x2D];
    private static readonly int[] MainHeaders = [0x08, 0x24];

    /// <summary>The blocks a figure write may touch, in the stages to write them in. The headers come last,
    /// because their sequence and checksums make games use the data. Until then, they use the older copy.</summary>
    public static IReadOnlyList<IReadOnlyList<int>> WriteStages { get; } =
    [
        [.. Enumerable.Range(0, Count).Where(IsWritable).Except(ExtensionHeaders).Except(MainHeaders)],
        ExtensionHeaders,
        MainHeaders,
    ];

    /// <summary>Whether <paramref name="block"/> holds a sector's keys and access bits instead of data.</summary>
    public static bool IsSectorTrailer(int block) => block % BlocksPerSector == BlocksPerSector - 1;

    /// <summary>Whether <paramref name="block"/> holds encrypted save data.</summary>
    public static bool IsEncrypted(int block) => block >= HeaderBlockCount && !IsSectorTrailer(block);

    /// <summary>Whether a figure write may touch <paramref name="block"/>. The last block of each save area
    /// is never edited and holds signature data on Imaginators figures, so it stays untouched.</summary>
    public static bool IsWritable(int block)
        => IsEncrypted(block) && block is not (LastBlockOfFirstArea or LastBlockOfSecondArea);
}
