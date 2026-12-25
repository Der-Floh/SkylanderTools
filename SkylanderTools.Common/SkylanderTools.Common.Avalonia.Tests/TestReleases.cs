using System.Security.Cryptography;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Data.Updates;
using SkylanderTools.Common.Avalonia.Tests.Fakes;

namespace SkylanderTools.Common.Avalonia.Tests;

internal static class TestReleases
{
    public static ReleaseAsset PortableZip { get; } = new()
    {
        Name = FakeAppInstallation.AssetName,
        DownloadUrl = new Uri($"{AppInfo.RepositoryUrl}/releases/download/v1.1.0/{FakeAppInstallation.AssetName}"),
        Size = FakeUpdateService.Download.Length,
        Sha256 = Convert.ToHexStringLower(SHA256.HashData(FakeUpdateService.Download)),
    };

    /// <summary>A release that every copy can use.</summary>
    public static AppRelease Newer { get; } = new()
    {
        Version = "1.1.0",
        PageUrl = new Uri($"{AppInfo.RepositoryUrl}/releases/tag/v1.1.0"),
        Assets = [PortableZip with { Name = "Other.App-win-x64-Portable.zip" }, PortableZip],
    };
}
