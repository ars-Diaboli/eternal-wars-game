using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Visual dressing in world units from the field's far left corner. No queries of the surrounding map (ADR-736).</summary>
public sealed class BattleLandscape
{
    private readonly uint _key;
    private readonly float _width;
    private const float Depth = BattleState.Height * CellSize;
    public const float CellSize = 0.5f;

    public BattleLandscape(TerrainType terrain, MapPosition location, int columns, bool ambush, SiegeLayout? siege)
    {
        _width = columns * CellSize;
        Meadow = terrain == TerrainType.Grass;
        Haven = siege?.Town?.Value == TownIds.Haven;
        Fort = siege?.FortLevel ?? 0;
        var key = Mix(1, (int)terrain, location.X, location.Y);
        key = Mix(key, location.Level, columns, BattleState.Height);
        foreach (var c in siege?.Town?.Value ?? string.Empty)
        {
            key = Mix(key, c, 0, 0);
        }

        _key = Mix(key, ambush ? 1 : 0, Fort, 0);
    }

    public bool Meadow { get; }
    public bool Haven { get; }
    public int Fort { get; }
    public float Pattern => Sample(0, 0, 0) * 100;

    public readonly record struct Prop(string Model, float X, float Z, float Size, float Turn, bool Casts);

    // Independent samples keep the same grove when an actor moves, a wall falls or a quality tier omits small plants.
    private static uint Mix(uint key, int group, int item, int channel)
    {
        unchecked
        {
            var h = key ^ ((uint)group * 0x9e3779b9u) ^ ((uint)item * 0x85ebca6bu) ^ ((uint)channel * 0xc2b2ae35u);
            h = (h ^ (h >> 16)) * 0x7feb352du;
            h = (h ^ (h >> 15)) * 0x846ca68bu;
            return h ^ (h >> 16);
        }
    }

    private float Sample(int group, int item, int channel) => (Mix(_key, group, item, channel) >> 8) / 16777216f;

    /// <summary>Leave an apron for machines on either side, the two towers, the keep and the defender's street.</summary>
    public bool Fits(float x, float z, float size)
    {
        var pad = (size * 0.5f) + 0.65f;
        if (x > -1 - pad && x < _width + 1 + pad && z > -pad && z < Depth + pad)
        {
            return false;
        }

        if (Fort == 3 && Math.Abs(x - ((SiegeRules.WallX + 0.5f) * CellSize)) < pad + CellSize &&
            z > -1 - pad && z < Depth + 1 + pad)
        {
            return false;
        }

        return Fort == 0 || x < _width || z < -pad || z > Depth + pad;
    }

    public IEnumerable<Prop> Surround(bool sparse)
    {
        if (!Meadow)
        {
            yield break;
        }

        // Stagger the skyline, with breaks for the distant meadow. Keep the near bank low.
        for (var i = 0; i < 80; i++)
        {
            var back = i < 48;
            var x = back ? (_width / 2) + ((Sample(1, i, 0) - 0.5f) * 42)
                : i % 2 == 0 ? -3f - (Sample(1, i, 0) * 7) : _width + 3f + (Sample(1, i, 0) * 7);
            var z = back ? -2.6f - (Sample(1, i, 1) * 10) : (Sample(1, i, 1) * 11) - 2;
            var size = 1.65f + (Sample(1, i, 2) * 2.45f);
            if (!Fits(x, z, size) || sparse && i % 3 == 0)
            {
                continue;
            }

            var model = (i % 5) switch
            {
                0 => "tree_silver_birch",
                1 or 2 => "tree_norway_spruce",
                _ => "tree_pedunculate_oak",
            };
            yield return new(model, x, z, size, Sample(1, i, 3) * 6.28f, z > -6);
        }

        for (var i = 0; i < 120; i++)
        {
            var x = (Sample(2, i, 0) * (_width + 16)) - 8;
            var z = (Sample(2, i, 1) * 21) - 6;
            var size = (0.55f + Sample(2, i, 2)) * (z > Depth ? 0.5f : 1f);
            if (!Fits(x, z, size) || sparse && i % 2 == 0)
            {
                continue;
            }

            yield return new((i % 4) switch
            {
                0 => "obstacle_ivy_crag",
                1 => "shrub_dog_rose",
                _ => "shrub_common_hazel",
            }, x, z, size, Sample(2, i, 3) * 6.28f, true);
        }

        // Low foreground clumps soften the near edge without hiding the last rank or the south tower.
        for (var i = 0; i < 10; i++)
        {
            var x = ((i + Sample(5, i, 0)) * (_width + 10) / 10) - 5;
            var z = Depth + 1.65f + (Sample(5, i, 1) * 2.45f);
            for (var j = 0; j < (sparse ? 2 : 4); j++)
            {
                var n = (i * 4) + j;
                var px = x + (Sample(6, n, 0) * 1.9f);
                var pz = z + Sample(6, n, 1);
                var size = 0.48f + (Sample(6, n, 2) * 0.87f);
                if (Fits(px, pz, size) && (Fort == 0 || px < SiegeRules.WallX * CellSize))
                {
                    yield return new(j == 0 ? "obstacle_ivy_crag" : "shrub_dog_rose", px, pz, size, Sample(6, n, 3) * 6.28f, false);
                }
            }
        }

        // Broken patches of low litter, never tall enough to suggest a blocker.
        for (var i = 0; i < 115; i++)
        {
            var x = (Sample(3, i, 0) * (_width + 10)) - 5;
            var z = (Sample(3, i, 1) * 18) - 4;
            if (Fort > 0 && x > (SiegeRules.WallX - SiegeRules.MoatColumns - 2) * CellSize)
            {
                continue;
            }

            for (var j = 0; j < (sparse ? 2 : 5); j++)
            {
                var n = (i * 5) + j;
                var px = x + Sample(4, n, 0);
                var pz = z + Sample(4, n, 1);
                var size = (Fits(px, pz, 0.50f) ? 0.29f : 0.055f) * (0.7f + Sample(4, n, 2));
                yield return new(j == 0 ? "clutter_white_clover" : "clutter_meadow_grass",
                    px, pz, size, Sample(4, n, 3) * 6.28f, false);
            }
        }
    }
}
