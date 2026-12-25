namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>The on-disk encoding of a `.sky` save file.</summary>
public enum SkyFileFormat
{
    /// <summary>A decrypted dump, as written by dump tools.</summary>
    Plain,

    /// <summary>A dump exactly as it is stored on the NFC tag, with encrypted save data.</summary>
    NFC
}
