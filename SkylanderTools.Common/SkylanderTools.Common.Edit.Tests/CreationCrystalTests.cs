using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class CreationCrystalTests
{
    [Fact]
    public void Deserialize_CreationCrystalId_ProducesCreationCrystalFile()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();

        // Act
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);

        // Assert
        Assert.IsType<CreationCrystalFile>(file);
    }

    [Fact]
    public void RoundTrip_PreservesByteAlignedBasics()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        file.Experience = 1434377;
        file.Money = 4321;
        file.CumulativeSeconds = 98765;
        file.Element = 6;
        file.Nickname = "Brawlrus";
        file.LastPlaced = new DateTime(2016, 10, 13, 9, 45, 0);
        file.LastReset = new DateTime(2016, 10, 1, 6, 5, 0);

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(1434377u, roundTripped.Experience);
        Assert.Equal((ushort)4321, roundTripped.Money);
        Assert.Equal(98765u, roundTripped.CumulativeSeconds);
        Assert.Equal(6, roundTripped.Element);
        Assert.Equal("Brawlrus", roundTripped.Nickname);
        Assert.Equal(new DateTime(2016, 10, 13, 9, 45, 0), roundTripped.LastPlaced);
        Assert.Equal(new DateTime(2016, 10, 1, 6, 5, 0), roundTripped.LastReset);
    }

    [Fact]
    public void Nickname_HasOneByteForEachCharacter()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        file.Nickname = "SIR HOODINGTON OF THE LONG NAMES";

        // Act
        var decrypted = serializer.Serialize(file, SkyFileFormat.Plain);

        // Assert
        Assert.Equal(CreationCrystalFile.MaxNicknameLength, file.Nickname.Length);
        Assert.Contains(
            new[] { FormatNotes.FirstAreaBlock, FormatNotes.SecondAreaBlock },
            area => FormatNotes.ReadBytes(decrypted, area, 0x20, 0x20).SequenceEqual("SIR HOODINGTON OF THE LONG NAMES"u8.ToArray()));
        Assert.Equal(file.Nickname, SkyFileTestHelper.RoundTrip(serializer, file).Nickname);
    }

    [Fact]
    public void RoundTrip_PreservesEveryPackedAppearanceField()
    {
        // Arrange: set each field to a distinct value that fits its bit width.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        foreach (var field in CyosAppearance.Fields)
            file.Appearance[field] = CreateValue(field);

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.All(CyosAppearance.Fields, field => Assert.Equal(CreateValue(field), roundTripped.Appearance[field]));

        static int CreateValue(CyosField field) => ((int)field * 37 + 11) & CyosAppearance.GetUnsetValue(field);
    }

    [Fact]
    public void WrittenCreationCrystal_HasValidChecksums()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        file.Money = 100;
        file.Appearance.BattleClass = 5;

        // Act
        var serialized = serializer.Serialize(file, SkyFileFormat.NFC);
        var reloaded = serializer.Deserialize(serialized);

        // Assert
        Assert.True(reloaded.IsChecksumValid);
        Assert.Equal(5, ((CreationCrystalFile)reloaded).Appearance.BattleClass);
    }

    [Fact]
    public void Appearance_FillsItsBytes()
        => Assert.Equal(CyosAppearance.ByteLength, (CyosAppearance.Fields.Sum(CyosAppearance.GetBitCount) + 7) / 8);

    [Fact]
    public void BattleClass_BringsTheWeaponsAndPowersThatGoWithIt()
    {
        var classes = SkyFileTestHelper.CreateRepository().GetBattleClasses();
        var appearance = new CyosAppearance { [CyosField.Head] = 23 };

        appearance.Apply(classes.Single(battleClass => battleClass.DisplayName == "Quickshot"));
        Assert.Equal((3, 200, 200, 300, 22), GetClassValues());

        appearance.Apply(classes.Single(battleClass => battleClass.DisplayName == "Bowslinger"));
        Assert.Equal((2, 106, 1023, 0, 27), GetClassValues());
        Assert.Equal(23, appearance[CyosField.Head]);

        (int, int, int, int, int) GetClassValues() => (appearance.BattleClass, appearance[CyosField.Weapon], appearance[CyosField.SecondaryWeapon],
            appearance[CyosField.WeaponPower], appearance[CyosField.SecretTechnique]);
    }

    [Fact]
    public void EffectiveElement_IsThatOfTheCrystalOrElseTheStoredOne()
    {
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(SkyFileTestHelper.CreateSerializer());
        file.Element = (byte)ImaginatorElement.Undead;
        file.Entry = new CreationCrystalEntry { Element = SkylanderElement.Magic };
        Assert.Equal(SkylanderElement.Magic, file.EffectiveElement);

        file.Entry = null;
        Assert.Equal(SkylanderElement.Undead, file.EffectiveElement);

        file.Element = (byte)ImaginatorElement.None;
        Assert.Null(file.EffectiveElement);
    }
}
