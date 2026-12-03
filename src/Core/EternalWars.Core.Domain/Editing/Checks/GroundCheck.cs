using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>
/// Roads and rivers on impassable terrain (ADR-467): one issue for each stretch of touching tiles (a river through a mountain range is one
/// issue, not one a tile), at its first tile in reading order, with the stretch's length.
/// </summary>
internal sealed class GroundCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Ground;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        var map = scenario.Map;
        bool Impassable(MapPosition p) => !scenario.Terrains.IsPassable(map.GetTerrain(p));
        bool BadRoad(MapPosition p) => map.Contains(p) && map.GetRoad(p) != RoadType.None && Impassable(p);
        bool BadRiver(MapPosition p) => map.Contains(p) && map.GetRiver(p) != RiverType.None && Impassable(p);
        var (roads, rivers) = (new MapFlood(map), new MapFlood(map));
        for (var level = 0; level < map.Levels; level++)
        {
            foreach (var position in map.Positions(level))
            {
                if (!roads.Contains(position) && BadRoad(position))
                {
                    yield return Issue("Road", position, Stretch(roads, position, BadRoad));
                }

                if (!rivers.Contains(position) && BadRiver(position))
                {
                    yield return Issue("River", position, Stretch(rivers, position, BadRiver));
                }
            }
        }
    }

    private static MapIssue Issue(string what, MapPosition first, int tiles) =>
        new(IssueSeverity.Warning, tiles == 1 ? $"{what} on impassable terrain." : $"{what} on impassable terrain ({tiles} tiles).", first);

    /// <summary>Floods from <paramref name="start"/> over the touching tiles (diagonals too) that are <paramref name="bad"/> (false off the map); how many it reached.</summary>
    private static int Stretch(MapFlood flood, MapPosition start, Func<MapPosition, bool> bad)
    {
        var before = flood.Count;
        flood.Add(start);
        while (flood.TryNext(out var cell))
        {
            foreach (var direction in DirectionExtensions.All)
            {
                var next = cell.Step(direction);
                if (!flood.Contains(next) && bad(next))
                {
                    flood.Add(next);
                }
            }
        }

        return flood.Count - before;
    }
}
