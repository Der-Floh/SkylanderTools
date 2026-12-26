using System.Diagnostics;
using System.Net;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.RPCS3;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class Rpcs3VirtualPortalTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(200);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Place_SendsOneLineWithSlotAndPath(bool useUnixSocket)
    {
        using var server = new FakeRpcs3Server(useUnixSocket, "ok 2\n");

        await new Rpcs3VirtualPortal(server.EndPoint, Timeout).PlaceAsync("/figures/Déjà Vu.sky", 2, Token);

        Assert.Equal(["load 2 /figures/Déjà Vu.sky"], server.Commands);
        Assert.Equal(0, server.UnreadBytes);
    }

    [Fact]
    public async Task Remove_SendsTheSlot()
    {
        using var server = new FakeRpcs3Server(useUnixSocket: false, "ok\n");

        await new Rpcs3VirtualPortal(server.EndPoint, Timeout).RemoveAsync(3, Token);

        Assert.Equal(["remove 3"], server.Commands);
    }

    [Fact]
    public async Task ReplacingAFigure_GivesTheGameTimeToNotice()
    {
        using var server = new FakeRpcs3Server(useUnixSocket: false, "ok\n");
        var portal = new Rpcs3VirtualPortal(server.EndPoint, Timeout);
        await portal.RemoveAsync(3, Token);
        var watch = Stopwatch.StartNew();

        await portal.PlaceAsync("/figures/Bash.sky", 3, Token);

        Assert.InRange(watch.ElapsedMilliseconds, 150, 5000);
        Assert.Equal(["remove 3", "load 3 /figures/Bash.sky"], server.Commands);
    }

    [Fact]
    public async Task GetFigures_ReturnsOnlyTheOccupiedSlots()
    {
        using var server = new FakeRpcs3Server(useUnixSocket: false,
            "slot0 empty\nslot1 loaded 453 12288\nslot2 empty\nslot3 empty\nslot4 empty\nslot5 empty\nslot6 empty\nslot7 loaded 16 0\nok\n");

        var figures = await new Rpcs3VirtualPortal(server.EndPoint, Timeout).GetFiguresAsync(Token);

        Assert.Equal([new LoadedFigure(1, 453, 12288), new LoadedFigure(7, 16, 0)], figures);
    }

    [Fact]
    public async Task RefusedRequest_ReportsTheReason()
    {
        using var server = new FakeRpcs3Server(useUnixSocket: false, "error not a skylander file\n");
        var portal = new Rpcs3VirtualPortal(server.EndPoint, Timeout);

        var exception = await Assert.ThrowsAsync<VirtualPortalException>(() => portal.PlaceAsync("/figures/broken.sky", 0, Token));

        Assert.Contains("not a skylander file", exception.Message);
    }

    [Fact]
    public async Task ConnectionClosedWithoutAnswer_IsReported()
    {
        using var server = new FakeRpcs3Server(useUnixSocket: false, string.Empty);
        var portal = new Rpcs3VirtualPortal(server.EndPoint, Timeout);

        await Assert.ThrowsAsync<VirtualPortalException>(() => portal.RemoveAsync(0, Token));
    }

    [Fact]
    public async Task HangingServer_FailsAfterTheTimeout()
    {
        using var server = new FakeRpcs3Server(useUnixSocket: false, answer: null);
        var portal = new Rpcs3VirtualPortal(server.EndPoint, ShortTimeout);
        var watch = Stopwatch.StartNew();

        Assert.False(await portal.IsAvailableAsync(Token));

        Assert.True(watch.Elapsed < Timeout);
    }

    [Fact]
    public async Task Cancellation_EndsTheRequest()
    {
        using var server = new FakeRpcs3Server(useUnixSocket: false, answer: null);
        using var cancellation = new CancellationTokenSource(ShortTimeout);
        var portal = new Rpcs3VirtualPortal(server.EndPoint, Timeout);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => portal.GetFiguresAsync(cancellation.Token));
    }

    [Fact]
    public async Task IsAvailable_TellsWhetherTheServerAnswers()
    {
        EndPoint endPoint;
        using (var server = new FakeRpcs3Server(useUnixSocket: false, "ok\n"))
        {
            endPoint = server.EndPoint;
            Assert.True(await new Rpcs3VirtualPortal(endPoint, Timeout).IsAvailableAsync(Token));
        }

        Assert.False(await new Rpcs3VirtualPortal(endPoint, Timeout).IsAvailableAsync(Token));
    }
}
