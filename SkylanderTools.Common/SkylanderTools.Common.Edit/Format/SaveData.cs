using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Edit.Crypto;

namespace SkylanderTools.Common.Edit.Format;

/// <summary>A figure's save data. The tag keeps two copies of each region, of which games use the one that
/// was written last.</summary>
/// <remarks>Spyro's Adventure only knows the main region and leaves whatever another game stored in the
/// extension region. A marker in the main region tells whether the extension region belongs to it.</remarks>
internal sealed class SaveData
{
    private const int SequenceOffset = 0x09;
    private const int ContentChecksumOffset = 0x0A;
    private const int DetailsChecksumOffset = 0x0C;
    private const int HeaderChecksumOffset = 0x0E;
    private const int DetailsOffset = 0x10;
    private const int DetailsLength = 0x30;
    private const int ExtensionMarkerOffset = 0x16;
    private const int ContentOffset = 0x40;

    private const int ExtensionOffset = 0x70;
    private const int ExtensionLength = 0x40;
    private const int ExtensionChecksumOffset = 0x70;
    private const int ExtensionSequenceOffset = 0x72;

    private const byte ExtensionMarker = 1;
    private const byte InitialSequence = 1;

    private readonly byte[] _data;
    private readonly byte[] _originalData;
    private readonly SaveLayout _layout;
    private BlankBlocks _blankBlocks;

    /// <summary>The latest copy of the main region. All zeros while the figure doesn't use it.</summary>
    public SaveArea Main { get; }

    /// <summary>The latest copy of the extension region. All zeros while the figure doesn't use it.</summary>
    public SaveArea Extension { get; }

    /// <summary>Whether a game or this app ever saved to the figure.</summary>
    public bool IsUsed { get; private set; }

    private bool IsExtensionUsed { get; set; }

    /// <summary>Opens the save data in <paramref name="data"/>, which edits are written to.</summary>
    /// <param name="data">The figure's decrypted dump.</param>
    /// <param name="blankBlocks">The blocks of the original dump that were never written.</param>
    /// <param name="layout">The layout of the figure's kind.</param>
    public SaveData(byte[] data, BlankBlocks blankBlocks, SaveLayout layout)
    {
        _data = data;
        _originalData = (byte[])data.Clone();
        _blankBlocks = blankBlocks;
        _layout = layout;

        Main = FindLatest(data, blankBlocks, SequenceOffset);
        IsUsed = !blankBlocks.Contains(Main.BlockAt(SequenceOffset));

        Extension = FindLatest(data, blankBlocks, ExtensionSequenceOffset);
        IsExtensionUsed = layout.HasExtension && IsUsed
            && !blankBlocks.Contains(Extension.BlockAt(ExtensionSequenceOffset))
            && (Main[ExtensionMarkerOffset] & ExtensionMarker) != 0;

        ReplaceUnusedRegions(new byte[data.Length]);
    }

    /// <summary>Whether <paramref name="data"/> holds save data that is already decrypted.</summary>
    /// <param name="data">The dump to check.</param>
    /// <param name="blankBlocks">The blocks of the dump that were never written.</param>
    public static bool IsDecrypted(byte[] data, BlankBlocks blankBlocks)
    {
        return IsReadable(SaveArea.First(data)) || IsReadable(SaveArea.Second(data));

        bool IsReadable(SaveArea area)
            => !blankBlocks.Contains(area.BlockAt(SequenceOffset))
                && area.ReadUInt16(HeaderChecksumOffset) == ComputeHeaderChecksum(area)
                && area.ReadUInt16(DetailsChecksumOffset) == ComputeDetailsChecksum(area);
    }

    /// <summary>Whether every checksum of the regions in use matches their content.</summary>
    public bool HasValidChecksums()
        => (!IsUsed
                || (Main.ReadUInt16(ContentChecksumOffset) == ComputeContentChecksum()
                    && Main.ReadUInt16(DetailsChecksumOffset) == ComputeDetailsChecksum(Main)
                    && Main.ReadUInt16(HeaderChecksumOffset) == ComputeHeaderChecksum(Main)))
            && (!IsExtensionUsed
                || Extension.ReadUInt16(ExtensionChecksumOffset) == ComputeExtensionChecksum());

    /// <summary>Finishes the edits: starts using regions that received their first data and updates the
    /// checksums. Regions without data stay as they were.</summary>
    /// <returns>The blocks that are still blank.</returns>
    public BlankBlocks Commit()
    {
        var hasExtensionData = _layout.HasExtension && HasData(Extension, ExtensionOffset, ExtensionLength);
        var isFirstSave = !IsUsed && (hasExtensionData || HasData(Main, 0, _layout.MainLength));

        if (isFirstSave)
        {
            StartRegion(Main, 0, _layout.MainLength, SequenceOffset);
            IsUsed = true;
        }

        // The first save sets up both regions, like in every game since Giants.
        if (_layout.HasExtension && !IsExtensionUsed && (isFirstSave || hasExtensionData))
        {
            StartRegion(Extension, ExtensionOffset, ExtensionLength, ExtensionSequenceOffset);
            Main[ExtensionMarkerOffset] |= ExtensionMarker;
            IsExtensionUsed = true;
        }

        if (IsUsed)
            UpdateChecksums();

        ReplaceUnusedRegions(_originalData);
        return _blankBlocks;
    }

    private void StartRegion(SaveArea area, int offset, int length, int sequenceOffset)
    {
        MarkBlocks(SaveArea.First(_data), offset, length, isBlank: true);
        MarkBlocks(SaveArea.Second(_data), offset, length, isBlank: true);
        MarkBlocks(area, offset, length, isBlank: false);
        area[sequenceOffset] = InitialSequence;
    }

    private void UpdateChecksums()
    {
        if (IsExtensionUsed)
            Extension.WriteUInt16(ExtensionChecksumOffset, ComputeExtensionChecksum());

        // The header checksum covers the other two, so it has to come last.
        Main.WriteUInt16(ContentChecksumOffset, ComputeContentChecksum());
        Main.WriteUInt16(DetailsChecksumOffset, ComputeDetailsChecksum(Main));
        Main.WriteUInt16(HeaderChecksumOffset, ComputeHeaderChecksum(Main));
    }

    private ushort ComputeContentChecksum()
        => Crc16.Compute([.. Main.ReadBytes(ContentOffset, _layout.ContentLength), .. new byte[_layout.ContentPadding]]);

    private ushort ComputeExtensionChecksum()
        => Crc16.Compute([0x06, 0x01, .. Extension.ReadBytes(ExtensionSequenceOffset, ExtensionLength - sizeof(ushort))]);

    private static ushort ComputeDetailsChecksum(SaveArea area)
        => Crc16.Compute(area.ReadBytes(DetailsOffset, DetailsLength));

    private static ushort ComputeHeaderChecksum(SaveArea area)
        => Crc16.Compute([.. area.ReadBytes(0, HeaderChecksumOffset), 0x05, 0x00]);

    private void ReplaceUnusedRegions(byte[] source)
    {
        if (!IsUsed)
            ReplaceRegion(source, 0, _layout.MainLength);
        if (_layout.HasExtension && !IsExtensionUsed)
            ReplaceRegion(source, ExtensionOffset, ExtensionLength);
    }

    private void ReplaceRegion(byte[] source, int offset, int length)
    {
        SaveArea.First(_data).WriteBytes(offset, SaveArea.First(source).ReadBytes(offset, length));
        SaveArea.Second(_data).WriteBytes(offset, SaveArea.Second(source).ReadBytes(offset, length));
    }

    private void MarkBlocks(SaveArea area, int offset, int length, bool isBlank)
    {
        for (var i = offset; i < offset + length; i += MifareBlocks.Size)
            _blankBlocks = _blankBlocks.With(area.BlockAt(i), isBlank);
    }

    private static bool HasData(SaveArea area, int offset, int length)
        => area.ReadBytes(offset, length).Any(value => value != 0);

    private static SaveArea FindLatest(byte[] data, BlankBlocks blankBlocks, int sequenceOffset)
    {
        var first = SaveArea.First(data);
        var second = SaveArea.Second(data);

        var isFirstBlank = blankBlocks.Contains(first.BlockAt(sequenceOffset));
        var isSecondBlank = blankBlocks.Contains(second.BlockAt(sequenceOffset));
        if (isFirstBlank != isSecondBlank)
            return isFirstBlank ? second : first;

        return IsNewer(second[sequenceOffset], first[sequenceOffset]) ? second : first;
    }

    /// <summary>Whether <paramref name="sequence"/> was written after <paramref name="other"/>. Every save
    /// counts up by one and wraps around, so 0 is newer than 255.</summary>
    public static bool IsNewer(byte sequence, byte other)
    {
        if (sequence == (byte)(other + 1))
            return true;
        if (other == (byte)(sequence + 1))
            return false;
        return sequence > other;
    }
}
