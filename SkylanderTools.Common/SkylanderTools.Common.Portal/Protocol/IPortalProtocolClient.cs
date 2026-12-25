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
    /// Writes a 1024-byte dump back to the given slot, skipping identity/trailer pages. Fires all writes
    /// in one batch (so each block's settle overlaps the writes after it), then reads them back to verify,
    /// rewriting only the mismatches. Aborts before writing anything if the portal's current block 0 no
    /// longer matches <paramref name="desiredDump"/>'s block 0 (the figure changed mid-edit).
    /// </summary>
    /// <param name="slotZeroBased">The zero-based portal slot to write to.</param>
    /// <param name="desiredDump">The 1024-byte dump to write.</param>
    /// <param name="timingOverride">Timing for this write, or null to use the client's configured timing.</param>
    PortalWriteResult TryWriteFullDump(int slotZeroBased, byte[] desiredDump, PortalWriteTiming? timingOverride = null);

    void SetColor(byte r, byte g, byte b);
}
