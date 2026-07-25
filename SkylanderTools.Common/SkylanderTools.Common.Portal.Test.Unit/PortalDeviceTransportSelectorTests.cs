using SkylanderTools.Common.Portal.Test.Unit.Fakes;
using SkylanderTools.Common.Portal.Transport;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

public class PortalDeviceTransportSelectorTests
{
    [Fact]
    public void TryOpen_StopsAtFirstSuccessfulCandidate()
    {
        // Arrange
        var first = new FakePortalDeviceTransport { DriverName = "First", OpenSucceeds = false };
        var second = new FakePortalDeviceTransport { DriverName = "Second", OpenSucceeds = true };
        var third = new FakePortalDeviceTransport { DriverName = "Third", OpenSucceeds = true };
        var selector = new PortalDeviceTransportSelector([first, second, third]);

        // Act
        var opened = selector.TryOpen();

        // Assert
        Assert.True(opened);
        Assert.Equal("Second", selector.DriverName);
        Assert.False(third.IsOpen);
    }

    [Fact]
    public void TryOpen_NoCandidateSucceeds_ReturnsFalse()
    {
        // Arrange
        var selector = new PortalDeviceTransportSelector(
        [
            new FakePortalDeviceTransport { OpenSucceeds = false },
            new FakePortalDeviceTransport { OpenSucceeds = false },
        ]);

        // Act & Assert
        Assert.False(selector.TryOpen());
        Assert.False(selector.IsOpen);
    }

    [Fact]
    public void TryOpen_AlreadyOpen_DoesNotRetryOtherCandidates()
    {
        // Arrange
        var active = new FakePortalDeviceTransport { DriverName = "Active", OpenSucceeds = true };
        var neverAsked = new FakePortalDeviceTransport { DriverName = "NeverAsked", OpenSucceeds = false };
        var selector = new PortalDeviceTransportSelector([active, neverAsked]);
        selector.TryOpen();

        // Act
        var openedAgain = selector.TryOpen();

        // Assert
        Assert.True(openedAgain);
        Assert.Equal("Active", selector.DriverName);
    }

    [Fact]
    public void DriverName_NoCandidateEverOpened_ReturnsNone()
    {
        // Arrange
        var selector = new PortalDeviceTransportSelector([]);

        // Act & Assert
        Assert.Equal("None", selector.DriverName);
    }

    [Fact]
    public void WriteAndRead_DelegateToTheOpenedCandidate()
    {
        // Arrange
        var winner = new FakePortalDeviceTransport { OpenSucceeds = true };
        winner.EnqueueRead([1, 2, 3]);
        var selector = new PortalDeviceTransportSelector([winner]);
        selector.TryOpen();

        // Act
        selector.Write([9, 8, 7]);
        var read = selector.TryRead(out var response, timeoutMilliseconds: 50);

        // Assert
        Assert.Single(winner.WrittenReports, w => w.SequenceEqual(new byte[] { 9, 8, 7 }));
        Assert.True(read);
        Assert.Equal([1, 2, 3], response);
    }

    [Fact]
    public void Write_NoCandidateOpen_Throws()
    {
        // Arrange
        var selector = new PortalDeviceTransportSelector([]);

        // Act & Assert
        Assert.Throws<PortalIOException>(() => selector.Write([0]));
    }

    [Fact]
    public void TryRead_NoCandidateOpen_Throws()
    {
        // Arrange
        var selector = new PortalDeviceTransportSelector([]);

        // Act & Assert
        Assert.Throws<PortalIOException>(() => selector.TryRead(out _, timeoutMilliseconds: 10));
    }

    [Fact]
    public void Dispose_DisposesEveryCandidate_NotJustTheActiveOne()
    {
        // Arrange
        var active = new FakePortalDeviceTransport { OpenSucceeds = true };
        var loser = new FakePortalDeviceTransport { OpenSucceeds = false };
        var selector = new PortalDeviceTransportSelector([active, loser]);
        selector.TryOpen();

        // Act
        selector.Dispose();

        // Assert
        Assert.False(active.IsOpen);
        Assert.False(loser.IsOpen);
    }
}
