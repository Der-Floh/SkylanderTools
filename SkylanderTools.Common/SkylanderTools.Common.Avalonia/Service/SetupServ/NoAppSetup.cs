namespace SkylanderTools.Common.Avalonia.Service.SetupServ;

/// <summary>An app that can't install itself, such as the web version or a copy for Windows.</summary>
public sealed class NoAppSetup : IAppSetup
{
    private const string NotSupportedMessage = "This copy of the app can't install itself.";

    public bool CanInstall => false;
    public bool IsInstalled => false;
    public string? InstallFolder => null;

    public void Install() => throw new InvalidOperationException(NotSupportedMessage);

    public void Uninstall() => throw new InvalidOperationException(NotSupportedMessage);
}
