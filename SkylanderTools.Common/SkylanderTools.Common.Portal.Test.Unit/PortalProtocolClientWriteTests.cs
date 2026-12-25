using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Test.Unit.Fakes;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

public class PortalProtocolClientWriteTests
{
    private const int StartOfSecondArea = 0x24;
    private static readonly int[] Headers = [0x11, 0x2D, 0x08, 0x24];
    private static readonly byte[] Identity = [0x01, 0x02, 0x03, 0x04, 0x04, 0x81, 0x01, 0x0F, 0xC4, 0, 0, 0, 0, 0, 0, 0x12];

    // Zero out every delay so the pipeline runs instantly in tests, but keep the retry/pass bounds.
    private static readonly PortalWriteTiming FastTiming = new()
    {
        WritePacingMilliseconds = 0,
        PostWriteSettleMilliseconds = 0,
        BlockRewriteSettleMilliseconds = 0,
    };

    [Fact]
    public void WriteDump_EveryBlockDiffers_WritesAllBlocksAWriteMayTouch()
    {
        // Arrange
        var device = CreateDevice();
        var transport = CreateTransport(device);

        // Act
        var result = new PortalProtocolClient(transport, FastTiming).WriteDump(0, BuildDesiredDump());

        // Assert
        Assert.True(result.Success);
        Assert.Equal((40, 0), (result.BlocksWritten, result.BlocksRewritten)); // a clean batch needs no rewrites
        for (var block = 0; block < 64; block++)
            Assert.Equal(MifareBlocks.IsWritable(block), GetWrittenBlocks(transport).Contains(block));
    }

    [Fact]
    public void WriteDump_OnlyWritesBlocksThatDiffer()
    {
        // Arrange
        var desired = BuildDesiredDump();
        var device = CreateDevice();
        Array.Copy(desired, device.Data, desired.Length);
        int[] changedBlocks = [0x25, 0x28, 0x24];
        foreach (var block in changedBlocks)
            device.Data[block * 16] ^= 0xFF;
        var transport = CreateTransport(device);

        // Act
        var result = new PortalProtocolClient(transport, FastTiming).WriteDump(0, desired);

        // Assert
        Assert.Equal(changedBlocks, GetWrittenBlocks(transport));
        Assert.Equal(changedBlocks.Length, result.BlocksWritten);
        Assert.Equal(desired, device.Data);
    }

    [Fact]
    public void WriteDump_WritesTheHeadersAfterTheData()
    {
        // Arrange
        var transport = CreateTransport(CreateDevice());

        // Act
        new PortalProtocolClient(transport, FastTiming).WriteDump(0, BuildDesiredDump());

        // Assert
        Assert.Equal(Headers, GetWrittenBlocks(transport).TakeLast(Headers.Length));
    }

    [Fact]
    public void WriteDump_DataCannotBeStored_LeavesTheHeadersAlone()
    {
        // Arrange
        var device = CreateDevice();
        device.StuckPages.Add(StartOfSecondArea + 1);
        var transport = CreateTransport(device);

        // Act
        var exception = Assert.Throws<PortalIOException>(() => new PortalProtocolClient(transport, FastTiming).WriteDump(0, BuildDesiredDump()));

        // Assert
        Assert.Contains($"Block {StartOfSecondArea + 1}", exception.Message);
        Assert.Empty(GetWrittenBlocks(transport).Intersect(Headers));
    }

    [Fact]
    public void WriteDump_DifferentFigure_AbortsBeforeAnyWrite()
    {
        // Arrange
        var device = CreateDevice();
        device.Data[0] ^= 0xFF;
        var transport = CreateTransport(device);

        // Act
        var exception = Assert.Throws<PortalIOException>(() => new PortalProtocolClient(transport, FastTiming).WriteDump(0, BuildDesiredDump()));

        // Assert
        Assert.Contains("changed", exception.Message);
        Assert.Empty(GetWrittenBlocks(transport));
    }

    [Fact]
    public void WriteDump_StuckPage_FailsAfterBoundedRewrites()
    {
        // Arrange
        var device = CreateDevice();
        device.StuckPages.Add(9); // page 9 never persists a write
        var transport = CreateTransport(device);
        var timing = FastTiming with { MaxVerifyPasses = 1, WriteVerifyAttempts = 3 };

        // Act
        Assert.Throws<PortalIOException>(() => new PortalProtocolClient(transport, timing).WriteDump(0, BuildDesiredDump()));

        // Assert: 1 batch write + 3 rewrite attempts in the single verify pass.
        Assert.Equal(4, GetWrittenBlocks(transport).Count(block => block == 9));
    }

    [Fact]
    public void WriteDump_PageFailsFirstWriteThenPersists_ConvergesOnRewrite()
    {
        // Arrange
        var device = CreateDevice();
        device.FailFirstWritePages.Add(8); // page 8 drops the batch write, persists on rewrite

        // Act
        var result = new PortalProtocolClient(CreateTransport(device), FastTiming).WriteDump(0, BuildDesiredDump());

        // Assert
        Assert.True(result.Success);
        Assert.Equal(1, result.BlocksRewritten); // only page 8 needed a rewrite
        Assert.Equal(BuildDesiredDump().Skip(8 * 16).Take(16), device.Data.Skip(8 * 16).Take(16));
    }

    [Fact]
    public void WriteDump_FigureTakenOff_StopsAtOnce()
    {
        // Arrange
        var transport = CreateTransport(CreateDevice(takenOffAfterWrites: 10));

        // Act
        var exception = Assert.Throws<PortalIOException>(() => new PortalProtocolClient(transport, FastTiming).WriteDump(0, BuildDesiredDump()));

        // Assert
        Assert.Contains("taken off", exception.Message);
        Assert.InRange(GetWrittenBlocks(transport).Count, 11, 18);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(20)]
    [InlineData(32)]
    [InlineData(35)]
    public void WriteDump_FigureSwapped_LeavesTheNewOneAlone(int swappedAfterWrites)
    {
        // Arrange
        var other = Enumerable.Repeat((byte)0xEE, 1024).ToArray();
        var device = CreateDevice(swappedAfterWrites, other);

        // Act
        Assert.Throws<PortalIOException>(() => new PortalProtocolClient(CreateTransport(device), FastTiming).WriteDump(0, BuildDesiredDump()));

        // Assert
        Assert.Same(other, device.Data);
        Assert.All(other, value => Assert.Equal(0xEE, value));
    }

    [Fact]
    public void WriteDump_WrongLength_Throws()
    {
        // Arrange
        var client = new PortalProtocolClient(new FakePortalDeviceTransport(), FastTiming);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => client.WriteDump(0, new byte[10]));
    }

    [Fact]
    public void WriteDump_UnreadableFigure_AbortsBeforeAnyWrite()
    {
        // Arrange: the transport never answers a read at all, so the identity check can't complete.
        var transport = new FakePortalDeviceTransport();

        // Act
        Assert.Throws<PortalIOException>(() => new PortalProtocolClient(transport, FastTiming).WriteDump(0, BuildDesiredDump()));

        // Assert
        Assert.Empty(GetWrittenBlocks(transport));
    }

    private static SimulatedPortalDevice CreateDevice(int? swappedAfterWrites = null, byte[]? nextFigure = null, int? takenOffAfterWrites = null)
    {
        var device = new SimulatedPortalDevice
        {
            SwappedAfterWrites = swappedAfterWrites,
            NextFigure = nextFigure,
            TakenOffAfterWrites = takenOffAfterWrites,
        };
        Array.Copy(Identity, device.Data, Identity.Length);
        return device;
    }

    private static FakePortalDeviceTransport CreateTransport(SimulatedPortalDevice device) => new() { Responder = device.HandleWrite };

    private static byte[] BuildDesiredDump()
        => [.. Identity, .. Enumerable.Range(Identity.Length, 1024 - Identity.Length).Select(i => (byte)((i % 250) + 1))];

    private static List<int> GetWrittenBlocks(FakePortalDeviceTransport transport)
        => [.. transport.WrittenReports.Where(report => report[1] == 0x57).Select(report => (int)report[3])];
}
