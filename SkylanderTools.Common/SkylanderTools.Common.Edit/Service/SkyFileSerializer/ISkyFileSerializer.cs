using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Service.SkyFileSerializer;

/// <summary>Converts between raw `.sky` file bytes and in-memory <see cref="SkyFile"/> models.</summary>
public interface ISkyFileSerializer
{
    /// <summary>Deserializes a raw byte buffer into a <see cref="SkyFile"/>, decrypting it first if it's NFC-formatted.</summary>
    /// <param name="data">The file's raw bytes. Must be exactly <see cref="SkyFile.FileSize"/> bytes.</param>
    SkyFile Deserialize(byte[] data);

    /// <summary>Reads and deserializes a `.sky` file from a stream.</summary>
    /// <param name="stream">The stream to read from.</param>
    SkyFile Deserialize(Stream stream);

    /// <summary>Reads and deserializes a `.sky` file from a stream, asynchronously.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="cancellationToken">A token to cancel the read.</param>
    Task<SkyFile> DeserializeAsync(Stream stream, CancellationToken cancellationToken = default);

    /// <summary>Serializes a file's current state back into raw bytes.</summary>
    /// <param name="file">The file to serialize.</param>
    /// <param name="format">The output encoding - <see cref="SkyFileFormat.NFC"/> encrypts and checksums the result.</param>
    byte[] Serialize(SkyFile file, SkyFileFormat format = SkyFileFormat.Plain);

    /// <summary>Serializes a figure as a brand-new, uninitialised dump - identity, id, variant, permissions
    /// and header checksum only, with both save areas left blank - so a game/emulator initialises the save
    /// area itself when the figure is first placed. Use this for freshly-created figures instead of
    /// <see cref="Serialize(SkyFile, SkyFileFormat)"/>, which emits an already-active save area that games reject.</summary>
    /// <param name="file">The figure whose id and variant identify the blank dump to produce.</param>
    byte[] SerializeUninitialized(SkyFile file);

    /// <summary>Serializes a file's current state and writes it to a stream.</summary>
    /// <param name="file">The file to serialize.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="format">The output encoding - <see cref="SkyFileFormat.NFC"/> encrypts and checksums the result.</param>
    void Serialize(SkyFile file, Stream stream, SkyFileFormat format = SkyFileFormat.Plain);

    /// <summary>Serializes a file's current state and writes it to a stream, asynchronously.</summary>
    /// <param name="file">The file to serialize.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="format">The output encoding - <see cref="SkyFileFormat.NFC"/> encrypts and checksums the result.</param>
    /// <param name="cancellationToken">A token to cancel the write.</param>
    Task SerializeAsync(SkyFile file, Stream stream, SkyFileFormat format = SkyFileFormat.Plain, CancellationToken cancellationToken = default);
}
