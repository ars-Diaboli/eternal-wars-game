using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Half-unit samples under the props, then long spans out to the camera skirt (ADR-737).</summary>
public sealed class BattleRelief
{
    private readonly float[,] _heights;
    public IReadOnlyList<float> X { get; }
    public IReadOnlyList<float> Z { get; }
    public float this[int x, int z] => _heights[x, z];

    internal BattleRelief(BattleLandscape land, float width, float depth)
    {
        X = [width / 2 - 192, -48, -32, -24, -18, -15, .. Samples(-12, width + 12),
            width + 15, width + 18, width + 24, width + 32, width + 48, width / 2 + 192];
        Z = [depth / 2 - 96, -35, -26, -20, -17, .. Samples(-14, depth + 4), depth + 8, depth + 16, depth / 2 + 96];
        _heights = new float[X.Count, Z.Count];
        var rise = land.Terrain switch
        {
            TerrainType.Subterranean => 2.5f,
            TerrainType.Highlands or TerrainType.Lava or TerrainType.RockyGround or TerrainType.CoalMine => 1.65f,
            TerrainType.Swamp or TerrainType.ShallowWater or TerrainType.Beach => 0.30f,
            TerrainType.Ice or TerrainType.CursedLands => 0.65f,
            _ => 1f,
        };
        for (var j = 0; j < Z.Count; j++)
        for (var i = 0; i < X.Count; i++)
            _heights[i, j] = Bank(land, width, depth, X[i], Z[j]) * rise;
    }

    private static IEnumerable<float> Samples(float from, float to)
    {
        for (var p = from; p <= to; p += BattleLandscape.CellSize) yield return p;
    }

    private static float Bank(BattleLandscape land, float width, float depth, float x, float z)
    {
        // Keep a level margin for machines and an uninterrupted street beyond a siege.
        var town = land.Fort > 0;
        var side = Math.Max(-x, town ? 0 : x - width) - 1.5f;
        var apron = town && x >= (SiegeRules.WallX - 4) * BattleLandscape.CellSize ? 2.5f : 1f;
        var back = -z - apron;
        var distance = Math.Max(side, back);
        if (distance <= 0 || z > depth + 2 || land.Terrain == TerrainType.Beach && z < 0) return 0;

        var phase = land.Pattern;
        var fold = MathF.Sin(x * 0.45f + z * 0.27f + phase);
        var shelf = MathF.Cos(z * 0.85f - x * 0.23f + phase * 0.37f);
        var crest = MathF.Sin(x * 0.94f + z * 0.65f + phase * 0.62f);
        var slope = Math.Clamp(distance * 0.36f, 0, 1);
        var ridge = Math.Clamp((distance - 2) * 0.13f, 0, 1);
        var bank = slope * (0.32f + 0.16f * shelf + 0.12f * crest)
            + ridge * (1.1f + 0.63f * fold + 0.34f * shelf);
        // An open saddle behind the round indicator, except in enclosed caverns.
        if (land.Family != SceneryFamilies.Deep)
            bank *= Math.Clamp(Math.Abs(x - width * 0.5f) * 0.17f, 0.22f, 1);
        return bank * Math.Clamp(1 - (z - depth * 0.48f) * 0.16f, 0, 1);
    }

    /// <summary>Use the triangle under the foot, including on the long outer spans.</summary>
    public float HeightAt(float x, float z)
    {
        var i = Interval(X, x);
        var j = Interval(Z, z);
        var u = Math.Clamp((x - X[i]) / (X[i + 1] - X[i]), 0, 1);
        var v = Math.Clamp((z - Z[j]) / (Z[j + 1] - Z[j]), 0, 1);
        var right = this[i + 1, j];
        var near = this[i, j + 1];
        return u + v <= 1
            ? this[i, j] * (1 - u - v) + right * u + near * v
            : this[i + 1, j + 1] * (u + v - 1) + right * (1 - v) + near * (1 - u);
    }

    private static int Interval(IReadOnlyList<float> axis, float p)
    {
        var low = 0;
        var high = axis.Count - 1;
        while (high - low > 1)
        {
            var mid = (low + high) / 2;
            if (axis[mid] <= p) low = mid;
            else high = mid;
        }
        return low;
    }
}
