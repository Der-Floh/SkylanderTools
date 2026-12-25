using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Format.Codecs;

/// <summary>Converts between the save data of one kind of figure and its in-memory model.</summary>
internal interface IFigureCodec
{
    /// <summary>The layout of the save data, or <see langword="null"/> if the kind has none that is modelled.</summary>
    SaveLayout? Layout { get; }

    /// <summary>Wraps a decrypted dump in the matching, still empty model.</summary>
    SkyFile Create(byte[] data);

    /// <summary>Fills <paramref name="file"/> from <paramref name="save"/>.</summary>
    void Read(SaveData save, SkyFile file);

    /// <summary>Writes the values of <paramref name="file"/> into <paramref name="save"/>.</summary>
    void Write(SkyFile file, SaveData save);
}

/// <summary>Base class of the codecs, holding what the save data of every kind has in common.</summary>
/// <param name="layout">The layout of the save data.</param>
/// <param name="create">Creates the empty model around a decrypted dump.</param>
internal abstract class FigureCodec<TFile>(SaveLayout layout, Func<byte[], TFile> create) : IFigureCodec
    where TFile : SkyFile
{
    protected const int TimeOnPortalOffset = 0x05;
    protected const int PlatformFlags2011Offset = 0x13;
    protected const int PlatformFlags2013Offset = 0x17;
    protected const int NicknameOffset = 0x20;
    protected const int LastPlacedOffset = 0x40;
    protected const int LastResetOffset = 0x50;

    /// <inheritdoc/>
    public SaveLayout? Layout => layout;

    /// <inheritdoc/>
    public SkyFile Create(byte[] data) => create(data);

    void IFigureCodec.Read(SaveData save, SkyFile file) => Read(save, (TFile)file);

    void IFigureCodec.Write(SkyFile file, SaveData save) => Write((TFile)file, save);

    protected abstract void Read(SaveData save, TFile file);

    protected abstract void Write(TFile file, SaveData save);
}
