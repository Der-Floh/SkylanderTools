namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>A parsed status-poll response.</summary>
internal readonly record struct PortalStatus(PortalState State, PortalPresence Presence);
