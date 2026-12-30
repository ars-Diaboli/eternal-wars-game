using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Objects;

/// <summary>A service can be used after paying for its entrance. Simply walking up beside it does not count.</summary>
public static class MapObjectVisitors
{
    /// <summary>The visitor whose army, purchases or lessons the player's commands and panel refer to.</summary>
    public static Hero? At(GameState state, MapObject site, PlayerId player)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(site);
        if (site.Footprint.IsAdjacent)
        {
            return state.HeroesOf(player).FirstOrDefault(hero => hero.AdjacentVisit == site.Id);
        }

        return state.HeroAt(site.VisitPosition) is { } standing && standing.Owner == player ? standing : null;
    }

    // Panel commands identify a site and a player, not a particular hero. Paying with another
    // of that player's heroes transfers the open service to the new visitor.
    internal static void Approach(GameState state, Hero hero, MapObject site)
    {
        hero.AdjacentVisit = null;
        if (site is CreatureDwelling)
        {
            // Capturing the dwelling also closes its previous owner's recruitment panel.
            foreach (var previous in state.Heroes.Where(h => h.AdjacentVisit == site.Id))
            {
                previous.AdjacentVisit = null;
            }

            hero.AdjacentVisit = site.Id;
        }
        else if (site is Marketplace or HillFort or WarMachineFactory or MapTavern or SkillSchool
            or ArtifactMerchant or RefugeeCamp or SacrificialAltar or Sanctuary)
        {
            if (At(state, site, hero.Owner) is { } previous)
            {
                previous.AdjacentVisit = null;
            }

            hero.AdjacentVisit = site.Id;
        }
    }
}
