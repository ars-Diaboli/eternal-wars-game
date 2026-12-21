using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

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
        Terrain = BattleBiome.Surface(terrain);
        Art = BattleBiome.Of(Terrain);
        Family = SceneryFamilies.Of(Terrain);
        Town = siege?.Town;
        Fort = siege?.FortLevel ?? 0;
        var key = Mix(1, (int)terrain, location.X, location.Y);
        key = Mix(key, location.Level, columns, BattleState.Height);
        foreach (var c in siege?.Town?.Value ?? string.Empty)
        {
            key = Mix(key, c, 0, 0);
        }

        _key = Mix(key, ambush ? 1 : 0, Fort, 0);
    }

    public TerrainType Terrain { get; }
    public BattleBiome Art { get; }
    public string Family { get; }
    public TownTypeId? Town { get; }
    public int Fort { get; }
    // The defender's yard has its own dark paving, even when the attacking army stands on snow.
    public int BrightColumns => !BattleBiome.Bright(Terrain) ? 0
        : Fort > 0 ? SiegeRules.WallX : (int)(_width / CellSize);

    public float Pattern => Sample(0, 0, 0) * 100;

    public readonly record struct Prop(string Model, float X, float Z, float Size, float Turn, bool Casts)
    {
        // A batch uses its largest scale. Do not let verge plants choose the detail
        // of the tiny litter scattered across the playable area.
        public bool Fine => Size < 0.1f;
    }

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

    /// <summary>One-unit ridge segments with a half-unit cap for odd lengths. Both ends stay in the cliff.</summary>
    public static IEnumerable<(float Center, float Length)> CliffSpans(int rows)
    {
        for (var start = 0; start < rows; start += 2)
        {
            var length = Math.Min(2, rows - start) * CellSize;
            yield return ((start * CellSize) + (length / 2), length);
        }
    }

    public IEnumerable<Prop> Surround(bool sparse) =>
        Skyline(sparse).Concat(Understory(sparse)).Concat(GroundCover(sparse));

    private IEnumerable<Prop> Skyline(bool sparse)
    {
        // Stagger the skyline, with breaks for the distant meadow. Keep the near bank low.
        for (var i = 0; i < 80; i++)
        {
            var back = i < 48;
            var x = back ? (_width / 2) + ((Sample(1, i, 0) - 0.5f) * 42)
                : i % 2 == 0 ? -3f - (Sample(1, i, 0) * 7) : _width + 3f + (Sample(1, i, 0) * 7);
            var z = back ? -2.6f - (Sample(1, i, 1) * 10) : (Sample(1, i, 1) * 11) - 2;
            var size = 1.65f + (Sample(1, i, 2) * 2.45f);
            if (!Fits(x, z, size) || sparse && i % 3 == 0 || Sample(1, i, 4) * 100 >= Art.Density)
            {
                continue;
            }

            var model = i % 5 == 0 ? Art.Landmark : Art.Skyline;
            if (Terrain == TerrainType.Grass && i % 5 is 1 or 2)
            {
                model = "tree_norway_spruce";
            }

            yield return new(model, x, z, size, Sample(1, i, 3) * 6.28f, z > -6);
        }

        // One prominent landmark on the approach.
        if (Terrain != TerrainType.Grass)
        {
            var z = 2.4f + (Sample(7, 0, 0) * 3);
            yield return new(Art.Landmark, -4.25f, z, 3.9f, -0.25f, true);
        }
    }

    private IEnumerable<Prop> Understory(bool sparse)
    {
        for (var i = 0; i < 120; i++)
        {
            var x = (Sample(2, i, 0) * (_width + 16)) - 8;
            var z = (Sample(2, i, 1) * 21) - 6;
            var size = (0.55f + Sample(2, i, 2)) * (z > Depth ? 0.5f : 1f);
            if (!Fits(x, z, size) || sparse && i % 2 == 0)
            {
                continue;
            }

            var brush = i % 4 == 0 ? Art.Big : Art.Brush;
            if (Terrain == TerrainType.Grass && i % 4 == 1)
            {
                brush = "shrub_dog_rose";
            }

            yield return new(brush, x, z, size, Sample(2, i, 3) * 6.28f, true);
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
                    yield return new(j == 0 ? Art.Small : Art.Brush, px, pz, size, Sample(6, n, 3) * 6.28f, false);
                }
            }
        }
    }

    private IEnumerable<Prop> GroundCover(bool sparse)
    {
        // Broken patches of low litter, never tall enough to suggest a blocker.
        for (var i = 0; i < (Family == SceneryFamilies.Green ? 115 : 68); i++)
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
                yield return new(j == 0 ? Art.Litter : Art.Tuft,
                    px, pz, size, Sample(4, n, 3) * 6.28f, false);
            }
        }
    }
}
