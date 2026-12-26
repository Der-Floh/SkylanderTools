using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Common.Core.Extensions;

/// <summary>Helpers for <see cref="SkylanderGame"/>.</summary>
public static class SkylanderGameExtensions
{
    extension(SkylanderGame game)
    {
        /// <summary>The game's title without the "Skylanders" that all of them have in common.</summary>
        public string Title => game switch
        {
            SkylanderGame.SpyrosAdventure => "Spyro’s Adventure",
            SkylanderGame.Giants => "Giants",
            SkylanderGame.SwapForce => "SWAP Force",
            SkylanderGame.TrapTeam => "Trap Team",
            SkylanderGame.Superchargers => "SuperChargers",
            SkylanderGame.Imaginators => "Imaginators",
            _ => throw new ArgumentOutOfRangeException(nameof(game), game, "Not a Skylanders game."),
        };
    }
}
