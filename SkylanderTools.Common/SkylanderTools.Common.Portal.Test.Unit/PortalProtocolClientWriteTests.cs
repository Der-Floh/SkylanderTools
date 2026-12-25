using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Test.Unit.Fakes;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

public class PortalProtocolClientWriteTests
{
    // Zero out every delay so the pipeline runs instantly in tests, but keep the retry/pass bounds.
    private static readonly PortalWriteTiming FastTiming = new()
    {
        WritePacingMilliseconds = 0,
        PostWriteSettleMilliseconds = 0,
        BlockRewriteSettleMilliseconds = 0,
    };

    private static byte[] BuildDesiredDump(byte[] identityBlock0)
    {
        var dump = new byte[1024];
        Array.Copy(identityBlock0, dump, identityBlock0.Length);
        for (var i = identityBlock0.Length; i < dump.Length; i++)
            dump[i] = (byte)(i % 251); // arbitrary non-zero filler so a real write is observable
        return dump;
    }

    [Fact]
    public void TryWriteFullDump_IdentityMatches_SucceedsAndSkipsPolicyPages()
    {
        // Arrange
        var device = new SimulatedPortalDevice();
        var identity = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        Array.Copy(identity, device.Data, identity.Length);
        var transport = new FakePortalDeviceTransport { Responder = device.HandleWrite };
        var client = new PortalProtocolClient(transport, FastTiming);

        // Act
        var result = client.TryWriteFullDump(0, BuildDesiredDump(identity));

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.FailureReason);
        Assert.Equal(0, result.BlocksRewritten); // a clean batch needs no rewrites

        var writtenPages = transport.WrittenReports
            .Where(r => r[1] == 0x57)
            .Select(r => (int)r[3])
            .ToHashSet();

        for (var page = 0; page < 64; page++)
            Assert.Equal(MifareBlocks.IsWritable(page), writtenPages.Contains(page));
    }

    [Fact]
    public void TryWriteFullDump_IdentityMismatch_AbortsBeforeAnyWrite()
    {
        // Arrange
        var device = new SimulatedPortalDevice();
        Array.Copy(new byte[] { 0xAA, 0xBB, 0xCC, 0xDD }, device.Data, 4);
        var transport = new FakePortalDeviceTransport { Responder = device.HandleWrite };
        var client = new PortalProtocolClient(transport, FastTiming);
        var desired = BuildDesiredDump([0x01, 0x02, 0x03, 0x04]); // different identity than the device's

        // Act
        var result = client.TryWriteFullDump(0, desired);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("changed", result.FailureReason, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(transport.WrittenReports, r => r[1] == 0x57);
    }

    [Fact]
    public void TryWriteFullDump_StuckPage_FailsAfterBoundedRewrites()
    {
        // Arrange
        var device = new SimulatedPortalDevice();
        var identity = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        Array.Copy(identity, device.Data, identity.Length);
        device.StuckPages.Add(8); // page 8 never persists a write
        var transport = new FakePortalDeviceTransport { Responder = device.HandleWrite };
        var timing = FastTiming with { MaxVerifyPasses = 1, WriteVerifyAttempts = 3 };
        var client = new PortalProtocolClient(transport, timing);

        // Act
        var result = client.TryWriteFullDump(0, BuildDesiredDump(identity));

        // Assert
        Assert.False(result.Success);
        Assert.Contains("page 8", result.FailureReason, StringComparison.OrdinalIgnoreCase);

        // 1 batch write + 3 rewrite attempts in the single verify pass.
        var writesToPage8 = transport.WrittenReports.Count(r => r[1] == 0x57 && r[3] == 8);
        Assert.Equal(4, writesToPage8);
    }

    [Fact]
    public void TryWriteFullDump_PageFailsFirstWriteThenPersists_ConvergesOnRewrite()
    {
        // Arrange
        var device = new SimulatedPortalDevice();
        var identity = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        Array.Copy(identity, device.Data, identity.Length);
        device.FailFirstWritePages.Add(8); // page 8 drops the batch write, persists on rewrite
        var transport = new FakePortalDeviceTransport { Responder = device.HandleWrite };
        var client = new PortalProtocolClient(transport, FastTiming);

        // Act
        var result = client.TryWriteFullDump(0, BuildDesiredDump(identity));

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.FailureReason);
        Assert.Equal(1, result.VerifyPasses);   // converges in the first verify pass
        Assert.Equal(1, result.BlocksRewritten); // only page 8 needed a rewrite
    }

    [Fact]
    public void TryWriteFullDump_FigureTakenOff_StopsRetrying()
    {
        // Arrange
        var device = new SimulatedPortalDevice { TakenOffAfterWrites = 10 };
        var identity = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        Array.Copy(identity, device.Data, identity.Length);
        var transport = new FakePortalDeviceTransport { Responder = device.HandleWrite };
        var client = new PortalProtocolClient(transport, FastTiming);

        // Act
        var result = client.TryWriteFullDump(0, BuildDesiredDump(identity));

        // Assert
        Assert.False(result.Success);
        Assert.Contains("taken off", result.FailureReason);
        Assert.Equal(1, result.BlocksRewritten);
    }

    [Fact]
    public void TryWriteFullDump_WrongLength_Throws()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport();
        var client = new PortalProtocolClient(transport, FastTiming);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => client.TryWriteFullDump(0, new byte[10]));
    }

    [Fact]
    public void TryWriteFullDump_Block0Unreadable_FailsTheSafetyCheck()
    {
        // Arrange: the transport never answers a read at all, so the pre-write identity check can't complete.
        var transport = new FakePortalDeviceTransport();
        var client = new PortalProtocolClient(transport, FastTiming);

        // Act
        var result = client.TryWriteFullDump(0, BuildDesiredDump([0x01, 0x02, 0x03, 0x04]));

        // Assert
        Assert.False(result.Success);
        Assert.DoesNotContain(transport.WrittenReports, r => r[1] == 0x57);
    }
}
