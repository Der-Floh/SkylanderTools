using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Crypto;
using SkylanderTools.Common.Edit.Format;
using SkylanderTools.Common.Edit.Format.Codecs;

namespace SkylanderTools.Common.Edit.Service.SkyFileSerializer;

/// <inheritdoc cref="ISkyFileSerializer"/>
/// <summary>Creates a serializer backed by the given catalog.</summary>
/// <param name="repository">The catalog used to tell what kind of figure a file belongs to.</param>
public sealed class SkyFileSerializer(ISkylanderRepository repository) : ISkyFileSerializer
{
    /// <inheritdoc/>
    public SkyObjectEntry? Identify(byte[] data)
    {
        var characterId = SkyFileHeader.ReadCharacterId(data);
        return repository.FindEntry(characterId, SkyFileHeader.ReadVariant(data)) ?? repository.FindEntry(characterId);
    }

    /// <inheritdoc/>
    public SkyFile Deserialize(byte[] data)
    {
        if (data.Length != SkyFile.FileSize)
            throw new InvalidDataException($"This is not a figure file. It has {data.Length} bytes instead of {SkyFile.FileSize}.");

        var blankBlocks = BlankBlocks.Find(data);
        var format = SaveData.IsDecrypted(data, blankBlocks) ? SkyFileFormat.Plain : SkyFileFormat.NFC;

        var decrypted = (byte[])data.Clone();
        if (format == SkyFileFormat.NFC)
            SkyFileCrypto.Decrypt(decrypted, blankBlocks);

        var file = CreateFile(decrypted);
        file.Format = format;
        file.BlankBlocks = blankBlocks;

        var codec = FigureCodecs.For(file);
        if (codec.Layout is { } layout)
            codec.Read(new SaveData((byte[])decrypted.Clone(), blankBlocks, layout), file);
        return file;
    }

    /// <inheritdoc/>
    public SkyFile Deserialize(Stream stream)
    {
        var data = new byte[SkyFile.FileSize];
        stream.ReadExactly(data, 0, data.Length);
        return Deserialize(data);
    }

    /// <inheritdoc/>
    public async Task<SkyFile> DeserializeAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var data = new byte[SkyFile.FileSize];
        await stream.ReadAtLeastAsync(data, data.Length, cancellationToken: cancellationToken).ConfigureAwait(false);
        return Deserialize(data);
    }

    /// <inheritdoc/>
    public byte[] Serialize(SkyFile file, SkyFileFormat? format = null)
    {
        var data = (byte[])file.RawData.Clone();
        SkyFileHeader.WriteIdentity(data, file.CharacterId, file.Variant);

        var blankBlocks = file.BlankBlocks;
        var codec = FigureCodecs.For(file);
        if (codec.Layout is { } layout)
        {
            var save = new SaveData(data, blankBlocks, layout);
            codec.Write(file, save);
            blankBlocks = save.Commit();
        }

        if ((format ?? file.Format) == SkyFileFormat.NFC)
            SkyFileCrypto.Encrypt(data, blankBlocks);
        return data;
    }

    /// <inheritdoc/>
    public void Serialize(SkyFile file, Stream stream, SkyFileFormat? format = null)
    {
        var data = Serialize(file, format);
        stream.Write(data, 0, data.Length);
    }

    /// <inheritdoc/>
    public async Task SerializeAsync(SkyFile file, Stream stream, SkyFileFormat? format = null, CancellationToken cancellationToken = default)
    {
        var data = Serialize(file, format);
        await stream.WriteAsync(data, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public void ContinueFrom(SkyFile file, byte[] dump)
    {
        var saved = Deserialize(dump);
        file.RawData = saved.RawData;
        file.BlankBlocks = saved.BlankBlocks;
    }

    private SkyFile CreateFile(byte[] decrypted)
    {
        var entry = Identify(decrypted);
        var file = FigureCodecs.For(entry?.Type ?? SkyObjectType.Skylander).Create(decrypted);
        file.CharacterId = SkyFileHeader.ReadCharacterId(decrypted);
        file.Variant = SkyFileHeader.ReadVariant(decrypted);
        file.Entry = entry;
        return file;
    }
}
