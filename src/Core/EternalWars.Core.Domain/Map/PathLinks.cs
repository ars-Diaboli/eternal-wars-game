using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>
/// Which way a road or a river runs out of a tile, for drawing it as a strip (ADR-428): a tile links to each orthogonal neighbour that has
/// one too, and to a diagonal neighbour only when neither tile between them has one (a staircase of diagonal steps is drawn diagonal, a
/// corner of three tiles as an L, never a triangle). Any two kinds link (a dirt road runs on into a gravel one). Drawing only; the rules
/// read the tiles themselves.
/// </summary>
public static class PathLinks
{
    /// <summary>The eight directions, bit <c>i</c> of a link mask: north, north-east, east, south-east, south, south-west, west, north-west (y grows south).</summary>
    public static readonly IReadOnlyList<(int Dx, int Dy)> Directions = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    /// <summary>The links of tile (<paramref name="x"/>, <paramref name="y"/>) where <paramref name="has"/> tells which tiles have a path; 0 when it has none.</summary>
    public static int Of(Func<int, int, bool> has, int x, int y)
    {
        if (!has(x, y))
        {
            return 0;
        }

        var mask = 0;
        for (var i = 0; i < Directions.Count; i++)
        {
            var (dx, dy) = Directions[i];
            if (!has(x + dx, y + dy) || (dx != 0 && dy != 0 && (has(x + dx, y) || has(x, y + dy))))
            {
                continue;
            }

            mask |= 1 << i;
        }

        return mask;
    }

    /// <summary>The road's links out of <paramref name="position"/>.</summary>
    public static int Roads(AdventureMap map, MapPosition position) =>
        Of((x, y) => map.Contains(new MapPosition(x, y, position.Level)) && map.GetRoad(new MapPosition(x, y, position.Level)) != RoadType.None, position.X, position.Y);

    /// <summary>The river's links out of <paramref name="position"/>.</summary>
    public static int Rivers(AdventureMap map, MapPosition position) =>
        Of((x, y) => map.Contains(new MapPosition(x, y, position.Level)) && map.GetRiver(new MapPosition(x, y, position.Level)) != RiverType.None, position.X, position.Y);

    /// <summary>
    /// Whether a tile with <paramref name="links"/> is a plain stretch: one straight line through it (two opposite links). Bends, forks, ends
    /// and lone tiles are not, and take a joint piece where one is drawn.
    /// </summary>
    public static bool IsStraight(int links) => links is (1 << 0 | 1 << 4) or (1 << 1 | 1 << 5) or (1 << 2 | 1 << 6) or (1 << 3 | 1 << 7);
}
