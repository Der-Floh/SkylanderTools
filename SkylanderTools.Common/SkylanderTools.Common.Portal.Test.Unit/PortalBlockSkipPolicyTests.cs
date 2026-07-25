using SkylanderTools.Common.Portal.Protocol;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

public class PortalBlockSkipPolicyTests
{
    [Fact]
    public void ShouldSkipWrite_MatchesExpectedSkipSet()
    {
        // Arrange: locks in the exact skip set so any drift from SkyFileCrypto.ShouldSkipBlock in
        // SkylanderTools.Common.Edit (which this intentionally duplicates) is caught here.
        var expectedSkip = new HashSet<int>();
        for (var page = 0; page < 8; page++)
            expectedSkip.Add(page);
        for (var page = 3; page < 64; page += 4)
            expectedSkip.Add(page);
        expectedSkip.Add(34);
        expectedSkip.Add(62);

        // Act & Assert
        for (var page = 0; page < 64; page++)
            Assert.Equal(expectedSkip.Contains(page), PortalBlockSkipPolicy.ShouldSkipWrite(page));
    }
}
