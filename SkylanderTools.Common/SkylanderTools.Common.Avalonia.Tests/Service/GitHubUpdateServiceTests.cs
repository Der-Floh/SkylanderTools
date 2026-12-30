using System.Net;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Data.Updates;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Service;

public sealed class GitHubUpdateServiceTests : IDisposable
{
    private const string Download = "portable";

    private readonly TemporaryFolder _folder = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string DownloadPath => _folder.Combine("packages", "app.zip");

    public void Dispose() => _folder.Dispose();

    [Theory]
    [InlineData("v1.2.0", "1.1.0", "1.2.0")]
    [InlineData("v10.0.0", "9.9.9", "10.0.0")]
    [InlineData("v1.1.0", "1.1.0-beta.2", "1.1.0")]
    [InlineData("v1.1.0", "1.1.0", null)]
    [InlineData("v1.1.0", "1.1.0+build.5", null)]
    [InlineData("v1.0.0", "1.1.0", null)]
    public async Task FindNewerRelease_OnlyFindsANewerOne(string tag, string running, string? expected)
    {
        using var service = Create(new StubHandler(HttpStatusCode.OK, $$"""{"tag_name":"{{tag}}"}"""), running);

        var release = await service.FindNewerReleaseAsync(Token);

        Assert.Equal(expected, release?.Version);
    }

    [Fact]
    public async Task FindNewerRelease_LinksToItsPageInTheRepository()
    {
        using var service = Create(new StubHandler(HttpStatusCode.OK, """{"tag_name":"v1.2.0","html_url":"https://example.com/elsewhere"}"""));

        var release = await service.FindNewerReleaseAsync(Token);

        Assert.Equal(new Uri("https://github.com/Der-Floh/SkylanderTools/releases/tag/v1.2.0"), release?.PageUrl);
    }

    [Fact]
    public async Task FindNewerRelease_AsksGitHubForItsNewestRelease()
    {
        var handler = new StubHandler(HttpStatusCode.OK, """{"tag_name":"v1.1.0"}""");
        using var service = Create(handler);

        await service.FindNewerReleaseAsync(Token);

        Assert.Equal(new Uri("https://api.github.com/repos/Der-Floh/SkylanderTools/releases/latest"), handler.Request?.RequestUri);
        Assert.Contains("application/vnd.github+json", handler.Request!.Headers.Accept.Select(accept => accept.MediaType));
        Assert.Contains(handler.Request.Headers.UserAgent, agent => agent.Product is { Name: "Test.App", Version: "1.1.0" });
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "not a release")]
    [InlineData(HttpStatusCode.Forbidden, """{"message":"API rate limit exceeded"}""")]
    public async Task FindNewerRelease_WithoutAReleaseInTheAnswer_Fails(HttpStatusCode status, string body)
    {
        using var service = Create(new StubHandler(status, body));

        await Assert.ThrowsAsync<UpdateException>(() => service.FindNewerReleaseAsync(Token));
    }

    [Fact]
    public async Task FindNewerRelease_WhileOnlyPrereleasesAreOut_FindsNone()
    {
        using var service = Create(new StubHandler(HttpStatusCode.NotFound, """{"message":"Not Found"}"""));

        Assert.Null(await service.FindNewerReleaseAsync(Token));
    }

    [Fact]
    public async Task FindNewerRelease_ListsItsFilesWithTheirChecksums()
    {
        const string release = """
            {"tag_name":"v1.2.0","assets":[
              {"name":"a.zip","browser_download_url":"https://example.com/a.zip","size":1234,"digest":"sha256:3ee6a1"},
              {"name":"b.AppImage","browser_download_url":"https://example.com/b.AppImage","size":99,"digest":null},
              {"name":"listed without an address","size":5}
            ]}
            """;
        using var service = Create(new StubHandler(HttpStatusCode.OK, release));

        var found = await service.FindNewerReleaseAsync(Token);

        Assert.Equal(
        [
            new ReleaseAsset { Name = "a.zip", DownloadUrl = new Uri("https://example.com/a.zip"), Size = 1234, Sha256 = "3ee6a1" },
            new ReleaseAsset { Name = "b.AppImage", DownloadUrl = new Uri("https://example.com/b.AppImage"), Size = 99 },
        ], found?.Assets ?? []);
    }

    [Fact]
    public async Task FindNewerRelease_OfADevelopmentBuild_IsRefused()
    {
        using var service = Create(new StubHandler(HttpStatusCode.OK, """{"tag_name":"v1.1.0"}"""), AppVersion.Unreleased);

        Assert.False(service.CanCheck);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.FindNewerReleaseAsync(Token));
    }

    [Fact]
    public async Task Download_SavesTheFileWhereAsked()
    {
        var handler = new StubHandler(HttpStatusCode.OK, Download);
        using var service = Create(handler);
        var asset = CreateAsset(Download);

        await service.DownloadAsync(asset, DownloadPath, Token);

        Assert.Equal(asset.DownloadUrl, handler.Request?.RequestUri);
        Assert.Equal(Download, await File.ReadAllTextAsync(DownloadPath, Token));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "tampered", "checksum")]
    [InlineData(HttpStatusCode.OK, "port", "incomplete")]
    [InlineData(HttpStatusCode.NotFound, Download, "404")]
    public async Task Download_OfAnotherFileThanListed_Fails(HttpStatusCode status, string body, string reason)
    {
        using var service = Create(new StubHandler(status, body));

        var exception = await Assert.ThrowsAsync<UpdateException>(() => service.DownloadAsync(CreateAsset(Download), DownloadPath, Token));

        Assert.Contains(reason, exception.Message, StringComparison.Ordinal);
    }

    private static ReleaseAsset CreateAsset(string content) => new()
    {
        Name = "app.zip",
        DownloadUrl = new Uri("https://example.com/app.zip"),
        Size = Encoding.UTF8.GetByteCount(content),
        Sha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))),
    };

    private static GitHubUpdateService Create(StubHandler handler, string runningVersion = "1.1.0")
        => new(new HttpClient(handler), TestServices.App, runningVersion, NullLogger<GitHubUpdateService>.Instance);

    /// <summary>Answers every request in the same way and keeps the last one.</summary>
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
