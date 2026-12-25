using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Edit.Crypto;

namespace SkylanderTools.Common.Edit.Format;

/// <summary>A figure's save data. The tag keeps two copies of each region. Games use the copy that was written
/// last, or the other one if its checksums are wrong, and always save to the copy they don't use. An
/// interrupted save therefore never destroys the last good one.</summary>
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

    /// <summary>The main region in use. All zeros while the figure doesn't use it.</summary>
    public SaveArea Main { get; private set; }

    /// <summary>The extension region in use. All zeros while the figure doesn't use it.</summary>
    public SaveArea Extension { get; private set; }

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

        Main = FindCurrent(SequenceOffset, IsMainValid);
        IsUsed = !blankBlocks.Contains(Main.BlockAt(SequenceOffset));

        Extension = FindCurrent(ExtensionSequenceOffset, IsExtensionValid);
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
        => (!IsUsed || IsMainValid(Main)) && (!IsExtensionUsed || IsExtensionValid(Extension));

    /// <summary>Finishes the edits like a game that saves: every changed region goes to the copy that isn't in
    /// use, and regions that received their first data are set up. Everything else stays as it was.</summary>
    /// <returns>The blocks that are still blank.</returns>
    public BlankBlocks Commit()
    {
        var hasExtensionData = _layout.HasExtension && HasData(Extension, ExtensionOffset, ExtensionLength);
        var isFirstSave = !IsUsed && (hasExtensionData || HasData(Main, 0, _layout.MainLength));

        // The first save sets up both regions, like in every game since Giants.
        var isFirstExtensionSave = _layout.HasExtension && !IsExtensionUsed && (isFirstSave || hasExtensionData);
        if (isFirstExtensionSave)
        {
            Main[ExtensionMarkerOffset] |= ExtensionMarker;
            StartRegion(Extension, ExtensionOffset, ExtensionLength, ExtensionSequenceOffset);
            IsExtensionUsed = true;
        }
        else if (IsExtensionUsed && NeedsSave(Extension, ExtensionOffset, ExtensionLength, IsExtensionValid))
        {
            Extension = SwitchCopy(Extension, ExtensionOffset, ExtensionLength, ExtensionSequenceOffset);
        }

        if (isFirstSave)
        {
            StartRegion(Main, 0, _layout.MainLength, SequenceOffset);
            IsUsed = true;
        }
        else if (IsUsed && NeedsSave(Main, 0, _layout.MainLength, IsMainValid))
        {
            Main = SwitchCopy(Main, 0, _layout.MainLength, SequenceOffset);
        }

        UpdateChecksums();
        ReplaceUnusedRegions(_originalData);
        return _blankBlocks;
    }

    private bool NeedsSave(SaveArea area, int offset, int length, Func<SaveArea, bool> isValid)
        => !isValid(area) || !area.ReadBytes(offset, length).SequenceEqual(area.In(_originalData).ReadBytes(offset, length));

    private SaveArea SwitchCopy(SaveArea current, int offset, int length, int sequenceOffset)
    {
        var target = current.OtherCopy;
        target.WriteBytes(offset, current.ReadBytes(offset, length));
        target[sequenceOffset]++;
        MarkBlocks(target, offset, length, isBlank: false);

        current.WriteBytes(offset, current.In(_originalData).ReadBytes(offset, length));
        return target;
    }

    private void StartRegion(SaveArea area, int offset, int length, int sequenceOffset)
    {
        MarkBlocks(area, offset, length, isBlank: false);
        MarkBlocks(area.OtherCopy, offset, length, isBlank: true);
        area[sequenceOffset] = InitialSequence;
    }

    // Regions that didn't change have valid checksums, which this leaves alone.
    private void UpdateChecksums()
    {
        if (IsExtensionUsed)
            Extension.WriteUInt16(ExtensionChecksumOffset, ComputeExtensionChecksum(Extension));
        if (!IsUsed)
            return;

        // The header checksum covers the other two, so it has to come last.
        Main.WriteUInt16(ContentChecksumOffset, ComputeContentChecksum(Main));
        Main.WriteUInt16(DetailsChecksumOffset, ComputeDetailsChecksum(Main));
        Main.WriteUInt16(HeaderChecksumOffset, ComputeHeaderChecksum(Main));
    }

    private bool IsMainValid(SaveArea area)
        => area.ReadUInt16(ContentChecksumOffset) == ComputeContentChecksum(area)
            && area.ReadUInt16(DetailsChecksumOffset) == ComputeDetailsChecksum(area)
            && area.ReadUInt16(HeaderChecksumOffset) == ComputeHeaderChecksum(area);

    private static bool IsExtensionValid(SaveArea area)
        => area.ReadUInt16(ExtensionChecksumOffset) == ComputeExtensionChecksum(area);

    private ushort ComputeContentChecksum(SaveArea area)
        => Crc16.Compute([.. area.ReadBytes(ContentOffset, _layout.ContentLength), .. new byte[_layout.ContentPadding]]);

    private static ushort ComputeExtensionChecksum(SaveArea area)
        => Crc16.Compute([0x06, 0x01, .. area.ReadBytes(ExtensionSequenceOffset, ExtensionLength - sizeof(ushort))]);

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

    private SaveArea FindCurrent(int sequenceOffset, Func<SaveArea, bool> isValid)
    {
        var first = SaveArea.First(_data);
        var second = SaveArea.Second(_data);

        var isFirstBlank = _blankBlocks.Contains(first.BlockAt(sequenceOffset));
        var isSecondBlank = _blankBlocks.Contains(second.BlockAt(sequenceOffset));
        if (isFirstBlank != isSecondBlank)
            return isFirstBlank ? second : first;

        if (isValid(first) != isValid(second))
            return isValid(first) ? first : second;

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
