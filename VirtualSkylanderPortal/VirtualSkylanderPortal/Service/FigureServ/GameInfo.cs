using SkylanderTools.Common.Core.Data;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <summary>What the app shows of a game.</summary>
/// <param name="Game">The game.</param>
/// <param name="Name">Its title without the "Skylanders" that all of them have in common.</param>
/// <param name="Symbol">The path of the symbol of the figures that it introduced.</param>
public sealed record GameInfo(SkylanderGame Game, string Name, string Symbol);
