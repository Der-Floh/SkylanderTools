namespace SkylanderTools.Common.Avalonia.Service.ClipboardServ;

public interface IClipboardService
{
    /// <exception cref="InvalidOperationException">The platform offers no clipboard.</exception>
    Task SetTextAsync(string text);
}
