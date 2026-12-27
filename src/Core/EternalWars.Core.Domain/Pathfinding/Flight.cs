using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Pathfinding;

/// <summary>Airborne cells are search nodes, never places to stop, interact or begin a new day (ADR-767).</summary>
internal static class Flight
{
    internal static bool Over(RouteMap map, Hero hero, MapPosition tile)
    {
        if (!map.State.Map.Contains(tile) || (map.View == RouteView.Owner && !map.State.Fog.IsExplored(hero.Owner, tile)))
        {
            return false;
        }

        var terrain = map.State.Map.GetTerrain(tile);
        return terrain != TerrainType.Rock
            && (terrain == TerrainType.Water || map.CellAt(tile) is { Cell: FootprintCell.Blocked });
    }

    // A blocked interaction can be flown over, but the hero must land beside it to interact.
    internal static bool InTransit(RouteMap map, Hero hero, MapPosition tile) =>
        Over(map, hero, tile) || (map.CellAt(tile) is { Cell: FootprintCell.Adjacent } && !RouteRules.CanApproachPortal(map, hero, tile));

    // Encounters start from the previous tile. They must be approached from a place the hero can occupy.
    internal static bool SafeLanding(RouteMap map, Hero hero, MapPosition tile) =>
        RouteRules.Passable(map, hero, tile)
        && map.CellAt(tile) is not { Kind: MapObjectKind.Monster };

    // A gate requires a landing. Guards and visits below a continuing flight do not stop it.
    internal static (Onward Onward, MapObjectId? Gate) After(RouteMap map, Hero hero, MapPosition tile, bool teleported)
    {
        var next = RouteRules.After(map, hero, tile, teleported, pastGuards: true);
        return next.Onward == Onward.Teleport || map.CellAt(tile) is { Kind: MapObjectKind.Monster }
            ? next : (Onward.Walk, null);
    }

    internal static int? Price(RouteMap map, Hero hero, MapPosition from, MapPosition to, Direction direction,
        int spent, int budget, int[] terrainCosts, bool airborne, bool crossing)
    {
        var step = MovementRules.StepCost(map.State, hero, from, to, direction, terrainCosts, flying: true);
        if (airborne || crossing)
        {
            if (spent + step > budget || (airborne && !crossing && !SafeLanding(map, hero, to)))
            {
                return null;
            }
        }
        else if (spent + step > budget)
        {
            // Tomorrow's route is on foot.
            return MovementRules.StepCost(map.State, hero, from, to, direction, terrainCosts, flying: false);
        }

        return step;
    }
}
