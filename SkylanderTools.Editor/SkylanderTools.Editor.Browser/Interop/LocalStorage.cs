using System.Runtime.InteropServices.JavaScript;

namespace SkylanderTools.Editor.Browser.Interop;

/// <summary>The small storage the browser keeps for a website.</summary>
internal static partial class LocalStorage
{
    [JSImport("globalThis.localStorage.getItem")]
    internal static partial string? GetItem(string key);

    [JSImport("globalThis.localStorage.setItem")]
    internal static partial void SetItem(string key, string value);
}
