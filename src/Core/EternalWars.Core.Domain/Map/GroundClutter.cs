using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>The small pieces of ground clutter (RMG-20, ADR-425).</summary>
public enum ClutterKind
{
    /// <summary>A clump of grass (dry stalks on cold and dry ground).</summary>
    Tuft,

    /// <summary>A few pebbles.</summary>
    Pebbles,

    /// <summary>A wildflower.</summary>
    Flower,

    /// <summary>A reed.</summary>
    Reed,

    /// <summary>A bleached bone.</summary>
    Bone,
}

/// <summary>
/// One piece of ground clutter on a tile: its kind, where on the tile it stands (<paramref name="X"/>, <paramref name="Y"/> from the tile's
/// centre, in tiles, within ±<see cref="GroundClutter.Spread"/>), how far it is turned (<paramref name="Turn"/>, in turns, 0–1), its size
/// (<paramref name="Scale"/>, 0.7–1.3) and a shade (<paramref name="Shade"/>, 0–1) the view varies its colour by.
/// </summary>
public readonly record struct ClutterPiece(ClutterKind Kind, float X, float Y, float Turn, float Scale, float Shade);

/// <summary>
/// The ground clutter the map views scatter over open ground (RMG-20, ADR-425): grass tufts, pebbles, flowers, reeds and bones by the
/// tile's terrain, drawn from the tile's position alone, so the same tile always shows the same pieces. It is a look only: nothing of it is
/// kept in the map file, a save or the game state, and it never blocks. The views leave out tiles an object stands on (<see cref="On"/>
/// takes that) and draw it only while the graphics setting is on.
/// </summary>
public static class GroundClutter
{
    /// <summary>The most pieces one tile holds.</summary>
    public const int MaxPerTile = 3;

    /// <summary>How far from the tile's centre a piece stands, in tiles, either way: the largest piece, at its largest, stays on its tile.</summary>
    public const float Spread = 0.3f;

    /// <summary>
    /// The pieces on <paramref name="position"/>: none on a tile an object stands on (<paramref name="occupied"/>), with a road or a river, of
    /// water, rock or another terrain without clutter, or off the map.
    /// </summary>
    public static IReadOnlyList<ClutterPiece> On(AdventureMap map, MapPosition position, bool occupied = false)
    {
        if (occupied || !map.Contains(position) || map.GetRoad(position) != RoadType.None || map.GetRiver(position) != RiverType.None)
        {
            return [];
        }

        var terrain = map.GetTerrain(position);
        if (Look(terrain) is not var (perTile, kinds))
        {
            return [];
        }

        var total = kinds.Sum(k => k.Weight);
        var pieces = new List<ClutterPiece>(MaxPerTile);
        var seed = Mix(((ulong)(uint)position.X << 32) ^ ((ulong)(uint)position.Y << 8) ^ (ulong)(uint)position.Level ^ 0x6A09E667F3BCC909UL);
        for (var slot = 0; slot < MaxPerTile; slot++)
        {
            var draw = Mix(seed + (ulong)slot * 0x9E3779B97F4A7C15UL);
            if (Unit(draw, 0) >= perTile / MaxPerTile)
            {
                continue;
            }

            var pick = Unit(draw, 1) * total;
            var kind = kinds[^1].Kind;
            foreach (var (candidate, weight) in kinds)
            {
                if (pick < weight)
                {
                    kind = candidate;
                    break;
                }

                pick -= weight;
            }

            pieces.Add(new ClutterPiece(kind, (Unit(draw, 2) * 2 - 1) * Spread, (Unit(draw, 3) * 2 - 1) * Spread, Unit(draw, 4),
                0.7f + (Unit(draw, 5) * 0.6f), Unit(draw, 6)));
        }

        return pieces;
    }

    /// <summary>
    /// How many pieces a tile of <paramref name="terrain"/> holds on average (0 to <see cref="MaxPerTile"/>) and the kinds, by weight; null for
    /// terrain without clutter (water, rock). The averages are 40 % of the first ones (owner, ADR-434): the open ground reads calmer.
    /// </summary>
    public static (float PerTile, (ClutterKind Kind, int Weight)[] Kinds)? Look(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass => (0.56f, [(ClutterKind.Tuft, 60), (ClutterKind.Flower, 25), (ClutterKind.Pebbles, 15)]),
        TerrainType.ForestFloor => (0.56f, [(ClutterKind.Tuft, 55), (ClutterKind.Flower, 20), (ClutterKind.Pebbles, 25)]),
        TerrainType.Highlands => (0.48f, [(ClutterKind.Tuft, 55), (ClutterKind.Pebbles, 35), (ClutterKind.Flower, 10)]),
        TerrainType.Swamp => (0.52f, [(ClutterKind.Reed, 60), (ClutterKind.Tuft, 30), (ClutterKind.Pebbles, 10)]),
        TerrainType.Dirt => (0.4f, [(ClutterKind.Pebbles, 50), (ClutterKind.Tuft, 40), (ClutterKind.Bone, 10)]),
        TerrainType.Rough => (0.36f, [(ClutterKind.Pebbles, 70), (ClutterKind.Tuft, 20), (ClutterKind.Bone, 10)]),
        TerrainType.Wasteland => (0.32f, [(ClutterKind.Pebbles, 55), (ClutterKind.Bone, 30), (ClutterKind.Tuft, 15)]),
        TerrainType.CursedLands => (0.36f, [(ClutterKind.Bone, 50), (ClutterKind.Pebbles, 40), (ClutterKind.Tuft, 10)]),
        TerrainType.Sand => (0.24f, [(ClutterKind.Pebbles, 50), (ClutterKind.Bone, 25), (ClutterKind.Tuft, 25)]),
        TerrainType.Beach => (0.24f, [(ClutterKind.Pebbles, 60), (ClutterKind.Reed, 20), (ClutterKind.Tuft, 20)]),
        TerrainType.Snow => (0.2f, [(ClutterKind.Pebbles, 80), (ClutterKind.Tuft, 20)]),
        TerrainType.Ice => (0.12f, [(ClutterKind.Pebbles, 100)]),
        TerrainType.Lava => (0.24f, [(ClutterKind.Pebbles, 75), (ClutterKind.Bone, 25)]),
        TerrainType.Subterranean => (0.28f, [(ClutterKind.Pebbles, 85), (ClutterKind.Bone, 15)]),
        TerrainType.RockyGround => (0.32f, [(ClutterKind.Pebbles, 85), (ClutterKind.Tuft, 15)]),
        TerrainType.ShallowWater => (0.2f, [(ClutterKind.Reed, 100)]),
        TerrainType.Tundra => (0.44f, [(ClutterKind.Tuft, 65), (ClutterKind.Pebbles, 35)]),
        TerrainType.StoneCircles => (0.32f, [(ClutterKind.Pebbles, 85), (ClutterKind.Tuft, 15)]),
        TerrainType.CoalMine => (0.28f, [(ClutterKind.Pebbles, 100)]),
        _ => null,
    };

    /// <summary>A number in [0, 1) from the bits of <paramref name="draw"/> mixed with <paramref name="part"/>.</summary>
    private static float Unit(ulong draw, int part) => (Mix(draw ^ ((ulong)(part + 1) * 0xBF58476D1CE4E5B9UL)) >> 40) / (float)(1 << 24);

    /// <summary>SplitMix64's finaliser.</summary>
    private static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
