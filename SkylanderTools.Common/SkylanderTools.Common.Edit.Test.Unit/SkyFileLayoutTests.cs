using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyFileLayoutTests
{
    [Fact]
    public void ResolveSectionBase_BothVersionBytesZero_PrefersSectionA()
    {
        // Arrange
        var data = new byte[SkyFile.FileSize];

        // Act
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);

        // Assert
        Assert.Equal(SkyFileLayout.SectionABase, sectionBase);
    }

    [Fact]
    public void ResolveSectionBase_SectionBHasHigherVersion_PrefersSectionB()
    {
        // Arrange
        var data = new byte[SkyFile.FileSize];
        data[SkyFileLayout.SectionAVersionByte] = 1;
        data[SkyFileLayout.SectionBVersionByte] = 2;

        // Act
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);

        // Assert
        Assert.Equal(SkyFileLayout.SectionBBase, sectionBase);
    }

    [Fact]
    public void ResolveSectionBase_EqualVersions_PrefersSectionA()
    {
        // Arrange
        var data = new byte[SkyFile.FileSize];
        data[SkyFileLayout.SectionAVersionByte] = 5;
        data[SkyFileLayout.SectionBVersionByte] = 5;

        // Act
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);

        // Assert
        Assert.Equal(SkyFileLayout.SectionABase, sectionBase);
    }

    [Fact]
    public void ResolveType4Base_SectionBHasHigherVersion_PrefersSectionB()
    {
        // Arrange
        var data = new byte[SkyFile.FileSize];
        data[SkyFileLayout.SectionAType4Base] = 1;
        data[SkyFileLayout.SectionBType4Base] = 9;

        // Act
        var type4Base = SkyFileLayout.ResolveType4Base(data);

        // Assert
        Assert.Equal(SkyFileLayout.SectionBType4Base, type4Base);
    }

    [Fact]
    public void DetectFormat_BothVersionBytesZero_IsPlain()
    {
        // Arrange
        var data = new byte[SkyFile.FileSize];

        // Act
        var format = SkyFileLayout.DetectFormat(data);

        // Assert
        Assert.Equal(SkyFileFormat.Plain, format);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void DetectFormat_EitherVersionByteNonZero_IsNfc(bool sectionANonZero, bool sectionBNonZero)
    {
        // Arrange
        var data = new byte[SkyFile.FileSize];
        if (sectionANonZero)
            data[SkyFileLayout.SectionAVersionByte] = 1;
        if (sectionBNonZero)
            data[SkyFileLayout.SectionBVersionByte] = 1;

        // Act
        var format = SkyFileLayout.DetectFormat(data);

        // Assert
        Assert.Equal(SkyFileFormat.NFC, format);
    }

    [Fact]
    public void WritePermissions_WritesFileLevelPermissionsField()
    {
        // Arrange
        var data = new byte[SkyFile.FileSize];

        // Act
        SkyFileLayout.WritePermissions(data);

        // Assert
        Assert.Equal(SkyFileLayout.PermissionsValue, BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(SkyFileLayout.PermissionsOffset)));
    }

    [Fact]
    public void WritePermissions_WritesEveryBlockPermissionsField_StartingFromBlockOne()
    {
        // Arrange: block 0's permissions slot coincides with PermissionsOffset itself, so it
        // already carries PermissionsValue rather than BlockPermissionsValue.
        var data = new byte[SkyFile.FileSize];

        // Act
        SkyFileLayout.WritePermissions(data);

        // Assert
        Assert.Equal(SkyFileLayout.PermissionsValue, BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(SkyFileLayout.BlockPermissionsOffset)));
        for (var block = 1; block < SkyFileLayout.BlockCount; block++)
        {
            var offset = (block * SkyFileLayout.BlockSize) + SkyFileLayout.BlockPermissionsOffset;
            Assert.Equal(SkyFileLayout.BlockPermissionsValue, BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset)));
        }
    }
}
