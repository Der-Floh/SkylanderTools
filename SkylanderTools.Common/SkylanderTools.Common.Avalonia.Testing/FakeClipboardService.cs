using SkylanderTools.Common.Avalonia.Service.ClipboardServ;

namespace SkylanderTools.Common.Avalonia.Testing;

public sealed class FakeClipboardService : IClipboardService
{
    public string? Text { get; private set; }

    public Task SetTextAsync(string text)
    {
        Text = text;
        return Task.CompletedTask;
    }
}
