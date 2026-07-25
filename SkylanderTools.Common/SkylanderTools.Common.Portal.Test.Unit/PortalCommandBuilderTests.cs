using SkylanderTools.Common.Portal.Protocol;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

public class PortalCommandBuilderTests
{
    [Fact]
    public void BuildWake_IsThirtyThreeBytes_WithCommandR()
    {
        // Act
        var report = PortalCommandBuilder.BuildWake();

        // Assert
        Assert.Equal(33, report.Length);
        Assert.Equal(0x00, report[0]);
        Assert.Equal(0x52, report[1]);
        Assert.All(report.Skip(2), b => Assert.Equal(0, b));
    }

    [Fact]
    public void BuildActivate_SetsCommandAAndPayloadOne()
    {
        // Act
        var report = PortalCommandBuilder.BuildActivate();

        // Assert
        Assert.Equal(0x00, report[0]);
        Assert.Equal(0x41, report[1]);
        Assert.Equal(0x01, report[2]);
        Assert.All(report.Skip(3), b => Assert.Equal(0, b));
    }

    [Fact]
    public void BuildStatusPoll_SetsCommandS()
    {
        // Act
        var report = PortalCommandBuilder.BuildStatusPoll();

        // Assert
        Assert.Equal(0x53, report[1]);
        Assert.All(report.Skip(2), b => Assert.Equal(0, b));
    }

    [Fact]
    public void BuildReadBlock_PageZero_UsesPlusTwenty()
    {
        // Act
        var report = PortalCommandBuilder.BuildReadBlock(slotZeroBased: 0, pageIndex: 0);

        // Assert
        Assert.Equal(0x51, report[1]);
        Assert.Equal(0x20, report[2]);
        Assert.Equal(0x00, report[3]);
    }

    [Fact]
    public void BuildReadBlock_NonZeroPage_UsesPlusTen()
    {
        // Act
        var report = PortalCommandBuilder.BuildReadBlock(slotZeroBased: 2, pageIndex: 5);

        // Assert
        Assert.Equal(0x51, report[1]);
        Assert.Equal(2 + 0x10, report[2]);
        Assert.Equal(5, report[3]);
    }

    [Fact]
    public void BuildWriteBlock_NeverUsesPlusTwenty_EvenForPageZero()
    {
        // Arrange
        var payload = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();

        // Act
        var report = PortalCommandBuilder.BuildWriteBlock(slotZeroBased: 1, pageIndex: 0, payload);

        // Assert
        Assert.Equal(0x57, report[1]);
        Assert.Equal(1 + 0x10, report[2]);
        Assert.Equal(0x00, report[3]);
        Assert.Equal(payload, report.Skip(4).Take(16));
    }

    [Fact]
    public void BuildWriteBlock_RejectsWrongPayloadLength()
        // Act & Assert
        => Assert.Throws<ArgumentException>(() => PortalCommandBuilder.BuildWriteBlock(0, 0, new byte[15]));

    [Fact]
    public void BuildSetColor_SetsCommandCAndRgb()
    {
        // Act
        var report = PortalCommandBuilder.BuildSetColor(0x11, 0x22, 0x33);

        // Assert
        Assert.Equal(0x43, report[1]);
        Assert.Equal(0x11, report[2]);
        Assert.Equal(0x22, report[3]);
        Assert.Equal(0x33, report[4]);
    }
}
