namespace SkylanderTools.Common.Core.Protocol;

/// <summary>The single source of truth for which physical Mifare blocks a figure crypto/write pass must
/// leave untouched - the identity/key lead-in, every sector trailer, and the two extra plaintext blocks
/// that make up the real NFC layout. Shared by the Edit (crypto) and Portal (write) assemblies.</summary>
public static class MifareBlockSkipPolicy
{
    private const int LeadInBlockCount = 8;
    private const int FirstSectorTrailer = 3;
    private const int BlocksPerSector = 4;
    private const int PlaintextBlockA = 34;
    private const int PlaintextBlockB = 62;

    /// <summary>Whether the block at <paramref name="blockIndex"/> must stay plaintext / never be written.</summary>
    public static bool ShouldSkip(int blockIndex)
        => blockIndex < LeadInBlockCount
            || (blockIndex - FirstSectorTrailer) % BlocksPerSector == 0
            || blockIndex == PlaintextBlockA
            || blockIndex == PlaintextBlockB;
}
