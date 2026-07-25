namespace SkylanderTools.Common.Portal;

/// <summary>An error communicating with a physical portal device over USB.</summary>
public sealed class PortalIOException : Exception
{
    /// <summary>Creates a new <see cref="PortalIOException"/>.</summary>
    public PortalIOException(string message, Exception? inner = null) : base(message, inner) { }
}
