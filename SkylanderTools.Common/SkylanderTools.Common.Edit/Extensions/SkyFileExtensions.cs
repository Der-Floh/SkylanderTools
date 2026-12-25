using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Format;
using SkylanderTools.Common.Edit.Format.Codecs;

namespace SkylanderTools.Common.Edit.Extensions;

/// <summary>Integrity checks for a <see cref="SkyFile"/>.</summary>
/// <remarks>Extension properties rather than <see cref="SkyFile"/> members, because the knowledge about
/// checksums lives in this assembly.</remarks>
public static class SkyFileExtensions
{
    extension(SkyFile file)
    {
        /// <summary>Whether the checksums of the header and of the save data in use match their content, as of
        /// when the file was read.</summary>
        public bool IsChecksumValid
            => SkyFileHeader.IsChecksumValid(file.RawData) && (OpenSaveData(file)?.HasValidChecksums() ?? true);

        /// <summary>Whether the figure was never used, so that it holds no save data yet.</summary>
        public bool IsUnusedFigure => OpenSaveData(file) is { IsUsed: false };
    }

    private static SaveData? OpenSaveData(SkyFile file)
        => FigureCodecs.For(file).Layout is { } layout
            ? new SaveData((byte[])file.RawData.Clone(), file.BlankBlocks, layout)
            : null;
}
