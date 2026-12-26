using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// Whose walks and visits concern the player at this screen while several people play at once (a simultaneous day, ADR-366, ADR-761). A LAN client
/// is not told that the day is one: its state shows its own player as the current one while that player's turn is open.
/// </summary>
public static class WalkOwners
{
    /// <summary>
    /// Whether the heroes of <paramref name="owner"/> walk beside this screen's own, not behind them (<see cref="WalkPlayback.Book"/>): a person at
    /// another computer who plays at the same time. <paramref name="playsElsewhere"/> tells who does not play at this screen.
    /// </summary>
    public static bool WalkBeside(GameState state, PlayerId owner, Func<PlayerId, bool> playsElsewhere)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(playsElsewhere);
        return playsElsewhere(owner) && state.GetPlayer(owner).IsHuman && (state.IsSimultaneous || !playsElsewhere(state.CurrentPlayer.Id));
    }

    /// <summary>Whether <paramref name="hero"/> is on the map and the current player's, so what its visit opens is that player's to see.</summary>
    public static bool IsCurrentPlayers(GameState state, HeroId hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.MapHero(hero)?.Owner == state.CurrentPlayer.Id;
    }
}
