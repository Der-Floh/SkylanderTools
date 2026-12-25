namespace VirtualSkylanderPortal.Core;

/// <summary>A virtual portal can't be reached or refused a request.</summary>
/// <param name="message">What went wrong, in words the user understands.</param>
/// <param name="innerException">The technical cause, if there is one.</param>
public sealed class VirtualPortalException(string message, Exception? innerException = null)
    : Exception(message, innerException);
