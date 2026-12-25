using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Format.Codecs;

/// <summary>Wraps items, whose save data isn't modelled and therefore stays as it is.</summary>
internal sealed class ItemCodec : IFigureCodec
{
    /// <inheritdoc/>
    public SaveLayout? Layout => null;

    /// <inheritdoc/>
    public SkyFile Create(byte[] data) => new ItemFile(data);

    /// <inheritdoc/>
    public void Read(SaveData save, SkyFile file) { }

    /// <inheritdoc/>
    public void Write(SkyFile file, SaveData save) { }
}
