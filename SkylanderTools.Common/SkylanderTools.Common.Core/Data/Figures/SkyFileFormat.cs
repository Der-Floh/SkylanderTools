namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>The on-disk encoding of a `.sky` save file.</summary>
public enum SkyFileFormat
{
    /// <summary>An unencrypted, unformatted raw dump.</summary>
    Plain,

    /// <summary>A real NFC tag dump, with page checksums and encryption applied.</summary>
    NFC
}
