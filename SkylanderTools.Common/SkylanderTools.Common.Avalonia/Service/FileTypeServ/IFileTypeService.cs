namespace SkylanderTools.Common.Avalonia.Service.FileTypeServ;

/// <summary>Registers the app for .sky files. A file manager then opens them with the app and shows the figure of each one.</summary>
public interface IFileTypeService
{
    /// <summary>Whether this copy of the app can be registered.</summary>
    bool IsSupported { get; }

    /// <summary>Whether this copy is installed, and so gets registered without being asked.</summary>
    bool IsAutomatic { get; }

    bool IsRegistered { get; }

    /// <summary>Whether the files open in another app, although this one is registered.</summary>
    bool IsOtherAppChosen { get; }

    /// <summary>The page of the system settings where the user chooses the app for the files, or <see langword="null"/> if the app can do that by
    /// itself.</summary>
    string? SystemSettingsUrl { get; }

    /// <summary>Registers the app, or brings an earlier registration up to date. Can take a few seconds.</summary>
    /// <param name="replacesOtherApp">Whether to take the place of another app, if the system lets apps do that.</param>
    void Register(bool replacesOtherApp = false);

    void Unregister();
}
