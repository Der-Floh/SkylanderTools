namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Mid-level orchestration of the portal wire protocol over a single <see cref="Transport.IPortalDeviceTransport"/>.</summary>
internal interface IPortalProtocolClient : IDisposable
{
    bool IsOpen { get; }

    bool Connect();

    void Disconnect();

    void SendWakeHandshake();

    PortalStatus PollStatus();

    /// <summary>Reads the block that tells figures apart, or null if the figure can't be read right now.</summary>
    /// <param name="slotZeroBased">The zero-based portal slot to read.</param>
    byte[]? ReadIdentity(int slotZeroBased);

    /// <summary>Reads the first blocks, which tell what figure it is, or null if the figure can't be read right now.</summary>
    /// <param name="slotZeroBased">The zero-based portal slot to read.</param>
    byte[]? ReadHeader(int slotZeroBased);

    /// <summary>Reads the rest of a figure.</summary>
    /// <param name="slotZeroBased">The zero-based portal slot to read.</param>
    /// <param name="header">What <see cref="ReadHeader"/> returned for the figure.</param>
    /// <returns>All 1024 bytes of the figure.</returns>
    /// <exception cref="PortalIOException">The figure can't be read right now, or another one took its place.</exception>
    byte[] ReadDump(int slotZeroBased, byte[] header);

    /// <summary>
    /// Writes a 1024-byte dump back to the figure on the given slot, skipping identity/trailer pages and
    /// everything that is already stored. The older copy of the save data stays usable until the new one is
    /// complete, so an interrupted write never breaks the figure.
    /// </summary>
    /// <param name="slotZeroBased">The zero-based portal slot to write to.</param>
    /// <param name="dump">The 1024-byte dump to write.</param>
    /// <param name="timingOverride">Timing for this write, or null to use the client's configured timing.</param>
    /// <exception cref="PortalIOException">The figure isn't completely written, for example because it was
    /// taken off or swapped. The message tells why.</exception>
    PortalWriteResult WriteDump(int slotZeroBased, byte[] dump, PortalWriteTiming? timingOverride = null);

    void SetColor(byte r, byte g, byte b);
}
