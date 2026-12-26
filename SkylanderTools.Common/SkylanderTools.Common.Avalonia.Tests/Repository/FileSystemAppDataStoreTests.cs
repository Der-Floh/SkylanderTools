using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Repository;

public sealed class FileSystemAppDataStoreTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Write_CreatesTheFolderAndLeavesOnlyTheDocument()
    {
        var folder = _folder.Combine("new");
        var store = new FileSystemAppDataStore(folder);
        Assert.Null(await store.ReadAsync("settings.json", Token));

        await store.WriteAsync("settings.json", new byte[] { 1 }, Token);
        await store.WriteAsync("settings.json", new byte[] { 2, 3 }, Token);

        Assert.Equal([2, 3], await store.ReadAsync("settings.json", Token));
        Assert.Equal([Path.Combine(folder, "settings.json")], Directory.GetFiles(folder));
    }

    [Theory]
    [InlineData("../settings.json")]
    [InlineData("sub/settings.json")]
    public async Task Names_CannotLeadOutOfTheFolder(string key)
        => await Assert.ThrowsAsync<ArgumentException>(() => new FileSystemAppDataStore(_folder.Path).WriteAsync(key, new byte[] { 1 }, Token));
}
