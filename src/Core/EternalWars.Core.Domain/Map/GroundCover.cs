using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Presentation;
using static EternalWars.Core.Domain.Map.GroundClutter;

namespace EternalWars.Core.Domain.Map;

/// <summary>A group of blades rooted at a point in map space. The turn is in radians.</summary>
public readonly record struct GrassPatch(float X, float Y, float Turn, float Size, float Shade);

/// <summary>Walkable vegetation in map coordinates (ADR-623). Each tile owns its roots, irrespective of how a view batches the map.</summary>
public static class GroundCover
{
    private const int Rows = 4;
    public const int MaxGrass = Rows * Rows;
    public const int MaxPoints = 17;
    private const float Step = 0.21f;

    /// <summary>A changed cell can interrupt a runner rooted up to this many tiles away, including its leaves.</summary>
    public const int Reach = 4;

    /// <summary>Catalogue pools for ambient scatter. Cut timber resembles a pickup. Floating plants need water.</summary>
    public static IEnumerable<string> Models(TerrainType terrain, ClutterKind kind)
    {
        if (kind == ClutterKind.Bone)
        {
            return ["clutter_bones"];
        }

        var dress = kind switch
        {
            ClutterKind.Tuft => SceneryArt.Tuft,
            ClutterKind.Flower => SceneryArt.Flower,
            ClutterKind.Reed => SceneryArt.Reed,
            _ => SceneryArt.Pebbles,
        };
        var models = SceneryArt.Default.Dressing(dress, terrain).Select(m => m.Model).Where(name => name switch
        {
            "clutter_sawn_logs" or "clutter_sawn_rounds" or "clutter_split_firewood" => false,
            "clutter_broken_birch" => terrain == TerrainType.Snow,
            "clutter_frogbit" or "clutter_duckweed" or "clutter_white_water_lily" or "clutter_water_crowfoot"
                or "clutter_lotus_bud" or "clutter_fringed_hearts" => terrain == TerrainType.ShallowWater,
            _ => true,
        });
        return kind == ClutterKind.Pebbles ? models.Concat(LooseStones(terrain)) : models;
    }

    // Small single-habitat pieces outside the shared scenery catalogue.
    private static string[] LooseStones(TerrainType terrain) => terrain switch
    {
        TerrainType.Beach => ["clutter_beach_driftwood", "clutter_beach_shells", "clutter_beach_shingle", "clutter_sand_shells"],
        TerrainType.CursedLands => ["clutter_cursed-lands_ash"],
        TerrainType.Dirt => ["clutter_dirt_clods", "clutter_dirt_molehill"],
        TerrainType.Highlands => ["clutter_highlands_slab"],
        TerrainType.Ice => ["clutter_ice_hoarfrost", "clutter_ice_shards", "clutter_ice_snow-dust"],
        TerrainType.Lava => ["clutter_lava_cinders", "clutter_lava_obsidian", "clutter_lava_slag"],
        TerrainType.RockyGround => ["clutter_rocky-ground_grit"],
        TerrainType.Rough => ["clutter_rough_gravel", "clutter_rough_stones"],
        TerrainType.ShallowWater => ["clutter_shallow-water_stone"],
        TerrainType.Snow => ["clutter_snow_crust"],
        TerrainType.Subterranean => ["clutter_subterranean_silt"],
        TerrainType.Wasteland => ["clutter_wasteland_charred", "clutter_wasteland_salt"],
        _ => [],
    };

    private static float Density(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass => 0.98f,
        TerrainType.Highlands => 0.64f,
        TerrainType.Swamp => 0.60f,
        TerrainType.ForestFloor => 0.42f,
        TerrainType.Tundra => 0.36f,
        TerrainType.Dirt => 0.28f,
        TerrainType.Rough => 0.19f,
        TerrainType.Beach => 0.12f,
        TerrainType.Wasteland => 0.08f,
        _ => 0f,
    };

    /// <summary>Jittered roots in long, ragged swathes with quiet gaps. Sample between cells so the edges cut across the grid.</summary>
    public static int Grass(AdventureMap map, MapPosition tile, bool occupied, Span<GrassPatch> output)
    {
        if (!Open(map, tile, occupied))
        {
            return 0;
        }

        var density = Density(map.GetTerrain(tile));
        if (density == 0)
        {
            return 0;
        }

        var seed = Seed(tile) ^ 0xD6E8FEB86659FD93UL;
        var count = 0;
        for (var i = 0; i < MaxGrass; i++)
        {
            var draw = Mix(seed + (uint)i);
            var chance = Unit(draw, 0);
            if (chance >= density)
            {
                continue;
            }

            var x = tile.X + (((i % Rows) + Unit(draw, 1)) / Rows) - 0.5f;
            var y = tile.Y + (((i / Rows) + Unit(draw, 2)) / Rows) - 0.5f;
            var sweep = Noise((0.63f * x) + (0.26f * y) + 11.37f, (0.96f * y) - (0.35f * x) + 7.19f);
            var clump = Noise((1.72f * x) - (0.93f * y) + 17.2f, (2.32f * y) + (0.51f * x) + 15.7f);
            var growth = Math.Clamp((1.55f * sweep) + (1.02f * clump) - 0.9f, 0, 1);
            if (chance < density * growth)
            {
                var size = 0.48f + (0.46f * growth) + (0.39f * Unit(draw, 3));
                output[count++] = new(x, y, (Unit(draw, 4) * 5.9f) + sweep, size, (0.38f * Unit(draw, 5)) + (0.62f * growth));
            }
        }

        return count;
    }

    // Match terrain_splat's value_noise so patches of bare loam follow the gaps between roots.
    private static float Noise(float x, float y)
    {
        static float Fract(float v) => v - MathF.Floor(v);
        static float Smooth(float v) => v * v * (3 - (2 * v));
        static float Hash(float x, float y)
        {
            var a = Fract(x * 0.1031f);
            var b = Fract(y * 0.1031f);
            var dot = (a * (b + 33.33f)) + (b * (a + 33.33f)) + (a * (a + 33.33f));
            return Fract(((a + dot) + (b + dot)) * (a + dot));
        }

        var (i, j) = (MathF.Floor(x), MathF.Floor(y));
        var u = Smooth(x - i);
        return float.Lerp(float.Lerp(Hash(i, j), Hash(i + 1, j), u),
            float.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), Smooth(y - j));
    }

    /// <summary>A low, tapering runner. Stop at the first incompatible cell, including at a corner grazed by a leaf.
    /// Only the viewer's occupied cells are supplied. A hidden object cannot shorten a visible vine.</summary>
    public static int Vine(AdventureMap map, MapPosition root, IReadOnlyDictionary<MapPosition, int> occupied, Span<Vector2> points,
        Func<MapPosition, bool>? explored = null)
    {
        if (explored?.Invoke(root) == false || !Open(map, root, occupied.ContainsKey(root)))
        {
            return 0;
        }

        var terrain = map.GetTerrain(root);
        var chance = terrain switch
        {
            TerrainType.ForestFloor => 0.129f,
            TerrainType.Swamp => 0.078f,
            TerrainType.Grass => 0.052f,
            _ => 0f,
        };
        var seed = Seed(root) ^ 0xA0761D6478BD642FUL;
        if (Unit(seed, 0) >= chance)
        {
            return 0;
        }

        var count = 1;
        points[0] = new(root.X + (0.44f * (Unit(seed, 1) - 0.5f)), root.Y + (0.44f * (Unit(seed, 2) - 0.5f)));
        var length = 10 + (int)(Unit(seed, 3) * (MaxPoints - 9));
        var heading = MathF.Tau * Unit(seed, 4);
        var phase = MathF.Tau * Unit(seed, 5);
        for (; count < length; count++)
        {
            var angle = heading + (0.84f * MathF.Sin(phase + (count * 0.67f))) + (0.42f * MathF.Cos(phase + (count * 0.34f)));
            var (sin, cos) = MathF.SinCos(angle);
            var end = points[count - 1] + (new Vector2(cos, sin) * Step);
            if (!Clear((points[count - 1] + end) / 2))
            {
                break;
            }

            points[count] = end;
        }

        return count >= 5 ? count : 0;

        bool Clear(Vector2 centre)
        {
            // Half a segment plus the leaf reach in either direction.
            const float radius = 0.24f;
            for (var y = (int)MathF.Floor(centre.Y + 0.5f - radius); y <= centre.Y + 0.5f + radius; y++)
            {
                for (var x = (int)MathF.Floor(centre.X + 0.5f - radius); x <= centre.X + 0.5f + radius; x++)
                {
                    var p = new MapPosition(x, y, root.Level);
                    if (explored?.Invoke(p) == false || !Open(map, p, occupied.ContainsKey(p)) || map.GetTerrain(p) != terrain)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
