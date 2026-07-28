using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Crypto;
using SkylanderTools.Common.Edit.Service;

namespace SkylanderTools.Common.Edit.Extensions;

/// <summary>Checksum/integrity checks for a <see cref="SkyFile"/>.</summary>
/// <remarks>
/// These are extension properties, not real <see cref="SkyFile"/> members: this keeps
/// checksum/layout knowledge in Edit (Core has no reference back to <see cref="SkyFileCrc"/>/
/// <see cref="SkyFileLayout"/>). Trade-off: invisible to reflection and unusable in XAML
/// <c>{Binding}</c> - if UI binding to these is ever needed, move this logic into Core instead.
/// </remarks>
public static class SkyFileExtensions
{
    extension(SkyFile file)
    {
        /// <summary>
        /// Whether the header CRC (and, for Skylander/Vehicle figures that have had NFC stats
        /// written at least once, the four NFC section checksums) match the recomputed values.
        /// Distinct from <c>IsUnusedFigure</c> - see that property's remarks.
        /// </summary>
        public bool IsChecksumValid
        {
            get
            {
                if (file is null)
                    throw new ArgumentNullException(nameof(file));

                if (!SkyFileCrc.VerifyHeader(file.RawData))
                    return false;

                if (file is not (SkylanderFile or VehicleFile or TrapFile or CreationCrystalFile))
                    return true;

                if (SkyFileLayout.DetectFormat(file.RawData) != SkyFileFormat.NFC)
                    return true;

                var sectionBase = SkyFileLayout.ResolveSectionBase(file.RawData);
                if (file is TrapFile)
                    return SkyFileCrc.VerifyTrapChecksums(file.RawData, sectionBase);
                if (file is CreationCrystalFile)
                    return SkyFileCrc.VerifyCyosChecksums(file.RawData, sectionBase);

                var type4Base = SkyFileLayout.ResolveType4Base(file.RawData);
                return SkyFileCrc.VerifyNfcChecksums(file.RawData, sectionBase, type4Base);
            }
        }

        /// <summary>
        /// The real tool's "Unused Figure" detector: an 8-bit additive check over absolute
        /// offset 0x8A-0x8D. These bytes physically alias the Type2/Type3 NFC checksum storage
        /// locations (when section A is active), and a real CRC16 output is effectively
        /// pseudo-random with respect to this relationship - so this is not an independent
        /// integrity signal. It's closer to "still has untouched/factory-default bytes there",
        /// true for a blank figure and expected to flip to false once real checksums are written.
        /// </summary>
        public bool IsUnusedFigure
        {
            get
            {
                if (file is null)
                    throw new ArgumentNullException(nameof(file));

                var data = file.RawData;
                var sum = (byte)(data[0x8A] + data[0x8B] + data[0x8C]);
                var expected = (byte)-data[0x8D];
                return sum == expected;
            }
        }
    }
}
