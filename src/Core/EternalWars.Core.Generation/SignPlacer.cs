using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 6's signs (ADR-419, RMG-19), after the treasure and the obelisks: one sign post a zone with free paths, its entrance beside a path and
/// none of its cells beside a pile's mouth or another entrance, with a line from <see cref="Lines"/>. Flavour only: no value, no guard.
/// Stream: <c>signs</c> per zone.
/// </summary>
public static class SignPlacer
{
    /// <summary>What a generated sign says (placeholders).</summary>
    public static IReadOnlyList<string> Lines { get; } =
    [
        "Turn back, traveller. Or do not: the road does not care.",
        "Beyond this point the maps are only guesses.",
        "The last one through here left in a hurry.",
        "Water ahead. Probably.",
        "Mind the wolves. The wolves do not mind you.",
        "Here the old kings fought, and nobody remembers why.",
        "Treasure hunters, keep to the path.",
        "This land belongs to whoever holds it.",
        "Rest here, if you dare to.",
        "Every path leads somewhere. Not every somewhere is kind.",
        "The guards were paid until the end of the month.",
        "No tolls today. Tomorrow, who knows.",
    ];

    public static void Place(MapTemplate template, GeneratedMap map, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        var streams = new SeedStreams(seed);
        var definition = map.Definition(BuiltInMapObjects.Sign);
        var (vx, vy) = definition.Footprint.VisitOffset;
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var tiles = map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).ToList();
            if (!tiles.Any(map.Paths.Contains))
            {
                continue;
            }

            var random = streams.For("signs", zone);
            for (var i = tiles.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (tiles[i], tiles[j]) = (tiles[j], tiles[i]);
            }

            foreach (var entrance in tiles.Where(t => Around(t).Any(map.Paths.Contains)))
            {
                var topLeft = entrance.Offset(-vx, -vy);
                var cells = definition.Footprint.OccupiedCells.Select(c => topLeft.Offset(c.Dx, c.Dy)).ToList();
                if (cells.All(c => map.Map.Contains(c) && map.Layout.ZoneAt(c.X, c.Y, c.Level) == zone && map.IsOpen(c) && !ObstacleFiller.Kept(map, c)
                                   && !Around(c).Any(n => map.Mouths.Contains(n) || map.CellAt(n) == FootprintCell.Visit)))
                {
                    map.Add(new SignPost(map.NextId(), definition, topLeft, Lines[random.Next(Lines.Count)]));
                    break;
                }
            }
        }
    }

    private static IEnumerable<MapPosition> Around(MapPosition p) => DirectionExtensions.All.Select(p.Step);
}
