using Avalonia.Platform.Storage;

namespace SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;

/// <summary>The place a figure was loaded from, which a save goes back to.</summary>
/// <param name="Name">The file name.</param>
/// <param name="LocalPath">The path on disk, or <see langword="null"/> where files have none (browser).</param>
/// <param name="File">The platform's handle to the file.</param>
public sealed record FigureLocation(string Name, string? LocalPath, IStorageFile? File);

/// <summary>The content of a figure file and the place it was read from.</summary>
/// <param name="Dump">The bytes of the file.</param>
/// <param name="Location">The place the file was read from.</param>
public sealed record FigureFile(byte[] Dump, FigureLocation Location);
