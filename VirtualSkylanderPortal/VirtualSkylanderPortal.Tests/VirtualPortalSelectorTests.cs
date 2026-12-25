using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class VirtualPortalSelectorTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private readonly FakeVirtualPortal _first = new() { Name = "First" };
    private readonly FakeVirtualPortal _second = new() { Name = "Second" };

    [Fact]
    public async Task Select_TakesTheFirstAvailablePortal()
    {
        _first.IsOnline = false;

        Assert.Same(_second, await new VirtualPortalSelector([_first, _second]).SelectAsync(Token));
    }

    [Fact]
    public async Task Select_StaysWithThePortalInUse()
    {
        var selector = new VirtualPortalSelector([_first, _second]);
        _first.IsOnline = false;
        await selector.SelectAsync(Token);

        _first.IsOnline = true;

        Assert.Same(_second, await selector.SelectAsync(Token));
    }

    [Fact]
    public async Task Select_WithoutAnAvailablePortal_ReturnsNull()
    {
        _first.IsOnline = false;

        Assert.Null(await new VirtualPortalSelector([_first]).SelectAsync(Token));
    }
}
