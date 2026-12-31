using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Remembers which figure each file shows.</summary>
public sealed class FakeFileIconService : IFileIconService
{
    public Dictionary<string, string?> Figures { get; } = [];

    public void Show(string path, SkyObjectEntry figure) => Figures[path] = figure.DisplayName;
}
