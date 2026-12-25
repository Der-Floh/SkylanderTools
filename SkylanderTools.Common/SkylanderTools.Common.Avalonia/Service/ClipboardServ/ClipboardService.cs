using Avalonia.Input.Platform;

using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Service.ClipboardServ;

public sealed class ClipboardService(ITopLevelProvider topLevelProvider) : IClipboardService
{
    public Task SetTextAsync(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var clipboard = topLevelProvider.GetTopLevel().Clipboard
            ?? throw new InvalidOperationException("The clipboard isn't available on this platform.");
        return clipboard.SetTextAsync(text);
    }
}
