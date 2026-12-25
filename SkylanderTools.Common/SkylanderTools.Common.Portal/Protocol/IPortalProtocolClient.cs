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

    /// <summary>Reads all 64 pages for the given slot and concatenates them into a 1024-byte dump.</summary>
    byte[] ReadFullDump(int slotZeroBased);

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
