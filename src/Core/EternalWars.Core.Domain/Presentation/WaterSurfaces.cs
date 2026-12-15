using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Indices in the shared water shader. These are appearances only (ADR-580).</summary>
public enum WaterSurface : byte
{
    Temperate,
    Lava,
    Acid,
    Subterranean,
    Cursed,
    Swamp,
    Tropical,
    Pond,
}

public static class WaterSurfaces
{
    /// <summary>
    /// One byte per tile, in row order. Derive the same styles after generation, loading and editor changes.
    /// Include the dry ring under the water mesh so a sloping bank keeps the colour of the body it borders.
    /// </summary>
    public static byte[] ForLevel(AdventureMap map, int level, IEnumerable<Scenery> scenery)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(scenery);
        var terrain = map.Terrains(level);
        var styles = new byte[terrain.Length];
        if (!terrain.Contains(TerrainType.Water) && !terrain.Contains(TerrainType.ShallowWater))
        {
            return styles;
        }

        var width = map.Width;
        var cues = new Dictionary<int, WaterSurface>();
        foreach (var piece in scenery)
        {
            if (piece.Position.Level != level || Cue(piece.Definition) is not { } style)
            {
                continue;
            }

            foreach (var (position, cell) in piece.OccupiedCells())
            {
                if (cell == FootprintCell.Blocked && map.Contains(position))
                {
                    cues[(position.Y * width) + position.X] = style;
                }
            }
        }

        var seen = new bool[terrain.Length];
        var body = new List<int>();
        var shore = new HashSet<int>();
        var votes = new int[8];
        for (var start = 0; start < terrain.Length; start++)
        {
            if (seen[start] || !IsWater(terrain[start]))
            {
                continue;
            }

            seen[start] = true;
            body.Clear();
            body.Add(start);
            shore.Clear();
            var walkable = false;
            // Diagonals meet on the smoothed bed. Count each shoreline tile just once.
            for (var i = 0; i < body.Count; i++)
            {
                var tile = body[i];
                walkable |= terrain[tile] == TerrainType.ShallowWater;
                var (x, y) = (tile % width, tile / width);
                for (var row = Math.Max(0, y - 1); row <= Math.Min(y + 1, map.Height - 1); row++)
                {
                    for (var col = Math.Max(0, x - 1); col <= Math.Min(x + 1, width - 1); col++)
                    {
                        var next = (row * width) + col;
                        if (!IsWater(terrain[next]))
                        {
                            shore.Add(next);
                        }
                        else if (!seen[next])
                        {
                            seen[next] = true;
                            body.Add(next);
                        }
                    }
                }
            }

            Array.Clear(votes);
            foreach (var tile in shore)
            {
                if (terrain[tile] != TerrainType.Rock)
                {
                    votes[(int)Bank(terrain[tile], body.Count)] += 2;
                }

                if (cues.TryGetValue(tile, out var cue))
                {
                    votes[(int)cue]++;
                }
            }

            foreach (var tile in body)
            {
                if (cues.TryGetValue(tile, out var cue))
                {
                    votes[(int)cue]++;
                }
            }

            // Never suggest a molten or corrosive crossing on walkable shallows.
            if (walkable)
            {
                votes[(int)WaterSurface.Lava] = votes[(int)WaterSurface.Acid] = 0;
            }

            var fallback = level == 0 ? WaterSurface.Temperate : WaterSurface.Subterranean;
            var best = votes.Max();
            var selected = Array.IndexOf(votes, best);
            var result = best == 0 || Array.LastIndexOf(votes, best) != selected ? (byte)fallback : (byte)selected;
            foreach (var tile in body)
            {
                styles[tile] = result;
            }

            foreach (var tile in shore)
            {
                styles[tile] = result;
            }
        }

        return styles;
    }

    private static bool IsWater(TerrainType terrain) => terrain is TerrainType.Water or TerrainType.ShallowWater;

    private static WaterSurface Bank(TerrainType terrain, int size) => terrain switch
    {
        TerrainType.Lava => WaterSurface.Lava,
        TerrainType.Wasteland => WaterSurface.Acid,
        TerrainType.Subterranean or TerrainType.CoalMine => WaterSurface.Subterranean,
        TerrainType.CursedLands => WaterSurface.Cursed,
        TerrainType.Swamp => WaterSurface.Swamp,
        TerrainType.Sand or TerrainType.Beach => WaterSurface.Tropical,
        TerrainType.Grass or TerrainType.ForestFloor when size <= 6 => WaterSurface.Pond,
        _ => WaterSurface.Temperate,
    };

    private static WaterSurface? Cue(MapObjectDefinition definition) => definition.Id switch
    {
        "scenery.cactus.date-palm" or "scenery.scrub.fan-palm" => WaterSurface.Tropical,
        _ => SceneryTable.KindOf(definition) switch
        {
            "marsh" or "backwater" or "mire" => WaterSurface.Swamp,
            "volcano" => WaterSurface.Lava,
            "forest" or "tree" => WaterSurface.Pond,
            _ => null,
        },
    };
}
