namespace SkylanderTools.Common.Avalonia.Service.FileTypeServ;

/// <summary>An app that no file manager can open files with, such as the web version.</summary>
public sealed class NoFileTypeService : IFileTypeService
{
    private const string NotSupportedMessage = "This copy of the app can't be registered for files.";

    public bool IsSupported => false;
    public bool IsAutomatic => false;
    public bool IsRegistered => false;
    public bool IsOtherAppChosen => false;
    public string? SystemSettingsUrl => null;

    public void Register(bool replacesOtherApp = false) => throw new InvalidOperationException(NotSupportedMessage);

    public void Unregister() => throw new InvalidOperationException(NotSupportedMessage);
}
