using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Service.FileTypeServ;

/// <summary>Leaves the pictures to the file manager.</summary>
public sealed class NoFileIconService : IFileIconService
{
    public void Show(string path, SkyObjectEntry figure) { }
}
