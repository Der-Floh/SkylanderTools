using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>What emulators call a figure: a whole one, or a half of a SWAP Force figure. There can be several of the same kind, each with a file of its own.</summary>
/// <param name="Entry">The catalog entry.</param>
/// <param name="File">The absolute path of its file, which is created on first use, or <see langword="null"/> if it was loaded from outside of the app.</param>
public sealed record FigureChip(SkyObjectEntry Entry, string? File)
{
    /// <summary>What tells the file apart from others of the same kind, for example "(L)" for "Trigger Happy (L).sky". <see langword="null"/> if it is only called
    /// like the figure.</summary>
    public string? Suffix => File is null ? null : FigureFileName.GetSuffix(Entry, File);

    /// <summary>Whether the other one can be the same chip. One from outside of the app could be any of its kind.</summary>
    public bool Matches(FigureChip other) => Entry == other.Entry && (File is null || other.File is null || File == other.File);
}
