using Avalonia.Headless;

using VirtualSkylanderPortal.Gui.Core;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

/// <summary>The UI thread of all tests that need one. Avalonia only supports a single one at a time.</summary>
public sealed class UiSession : IDisposable
{
    private readonly HeadlessUnitTestSession _session = HeadlessUnitTestSession.StartNew(typeof(App));

    public Task RunAsync(Func<Task> test) => _session.Dispatch(async () =>
    {
        await test();
        return true;
    }, CancellationToken.None);

    public void Dispose() => _session.Dispose();
}

[CollectionDefinition(Name)]
public sealed class UiCollection : ICollectionFixture<UiSession>
{
    public const string Name = "UI";
}
