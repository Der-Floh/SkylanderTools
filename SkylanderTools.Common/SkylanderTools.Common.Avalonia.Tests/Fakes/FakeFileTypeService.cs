using SkylanderTools.Common.Avalonia.Service.FileTypeServ;

namespace SkylanderTools.Common.Avalonia.Tests.Fakes;

/// <summary>Remembers whether the app is registered.</summary>
internal sealed class FakeFileTypeService : IFileTypeService
{
    public bool IsSupported { get; set; } = true;
    public bool IsAutomatic { get; set; } = true;
    public bool IsRegistered { get; private set; }
    public bool IsOtherAppChosen { get; set; }
    public string? SystemSettingsUrl { get; set; }

    /// <summary>What goes wrong when the registration changes, or <see langword="null"/> if nothing does.</summary>
    public string? Failure { get; set; }

    public void Register(bool replacesOtherApp = false) => Change(isRegistered: true);

    public void Unregister() => Change(isRegistered: false);

    private void Change(bool isRegistered)
    {
        if (Failure is not null)
            throw new IOException(Failure);
        IsRegistered = isRegistered;
    }
}
