using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Ground shared by the low plants and their soil. Only permanent, visible cover shapes it.</summary>
public sealed class BattleGroundPattern
{
    private readonly BattleLandscape _land;
    private readonly List<Patch> _patches = [];
    private readonly float _end;
    private const int Density = 8; // Four samples per cell. The material breaks up the edges at pixel scale.
    private const int SwathCount = 6 * 6;
    public const float Margin = 8;
    public int Width { get; }
    public int Height { get; }

    private enum Layer { Foot, Shelter, Dry }
    private readonly record struct Patch(float X, float Z, float Radius, float Depth, float Slope, Layer Layer);

    internal BattleGroundPattern(BattleLandscape land, float width, float depth, IReadOnlyList<BattleObstacle> obstacles)
    {
        _land = land;
        Width = (int)((width + 2 * Margin) * Density);
        Height = (int)((depth + 2 * Margin) * Density);
        _end = land.Fort > 0 ? (SiegeRules.WallX - SiegeRules.MoatColumns) * BattleLandscape.CellSize : width + 3;
        var forest = land.Terrain == TerrainType.ForestFloor;
        var slope = land.Sample(13, 0, 0) * 0.8f - 0.4f;

        // Interrupted swathes running across the last rank. In a clearing more of the
        // moss reaches in from the canopy. Dry litter gathers in longer streaks.
        for (var i = 0; i < SwathCount; i++)
        {
            var x = (i % 6 + land.Sample(14, i, 0)) * (_end + 3) / 6 - 3;
            var z = (i / 6 + land.Sample(14, i, 1)) * (depth + 6) / 6 - 3;
            var dry = (i + (int)(land.Sample(14, i / 6, 5) * 3)) % 3 == 1;
            var radius = (dry ? 2.4f : 1.4f) + land.Sample(14, i, 2) * 1.55f;
            var across = (forest && !dry ? 1.7f : 0.73f) + land.Sample(14, i, 3) * 0.94f;
            _patches.Add(new(x, z, radius, across, slope + land.Sample(14, i, 4) - 0.5f, dry ? Layer.Dry : Layer.Shelter));
        }

        foreach (var obstacle in obstacles.OrderBy(o => o.Id))
        {
            if (obstacle.Class is ObstacleClass.Rubble or ObstacleClass.Wall) continue;
            var rect = obstacle.Rect;
            var rx = rect.Width * BattleLandscape.CellSize / 2;
            var rz = rect.Height * BattleLandscape.CellSize / 2;
            var x = rect.X * BattleLandscape.CellSize + rx;
            var z = rect.Y * BattleLandscape.CellSize + rz;
            _patches.Add(new(x, z, rx + 0.52f, rz + 0.52f, 0, Layer.Foot));
            // The lee extends farther than the exposed soil. No dependency on obstacle order or health.
            _patches.Add(new(x + rx, z + 0.18f, rx + 1.2f, rz + 0.68f, slope, Layer.Shelter));
            _patches.Add(new(x - rx, z + rz, rx + 0.55f, 0.54f, -slope, Layer.Dry));
        }
    }

    internal IEnumerable<BattleLandscape.Prop> Plants(bool sparse)
    {
        var leafy = _land.Terrain is TerrainType.Grass or TerrainType.ForestFloor;
        // Dark rock chips read as specks against ice and snow. Keep them at the outcrop.
        var first = _land.Terrain is TerrainType.Snow or TerrainType.Ice ? SwathCount : 0;
        for (var i = first; i < _patches.Count; i++)
        {
            var patch = _patches[i];
            if (patch.Layer == Layer.Foot) continue;
            var count = patch.Layer == Layer.Dry || !leafy ? 6 : 12;
            for (var j = 0; j < (sparse ? count / 3 : count); j++)
            {
                var n = i * 12 + j;
                var cluster = i * 4 + j / 3;
                var along = (_land.Sample(16, cluster, 0) - 0.5f) * 1.28f + (_land.Sample(15, n, 0) - 0.5f) * 0.36f;
                var dx = along * patch.Radius;
                var across = ((_land.Sample(16, cluster, 1) - 0.5f) * 0.84f + (_land.Sample(15, n, 1) - 0.5f) * 0.40f) * (1 - along * along);
                var x = patch.X + dx;
                var z = patch.Z + dx * patch.Slope + across * patch.Depth;
                if (x > _end - 0.24f || _land.Fits(x, z, 0.50f)) continue;
                var size = (0.16f + 0.21f * _land.Sample(15, n, 2)) * (1 - 0.4f * Math.Abs(along));
                if (!leafy) size *= 0.65f;
                else if (i < SwathCount) size = Math.Max(0.10f, size * (j % 3 == 0 ? 0.64f : 0.85f));
                if (_land.Terrain == TerrainType.Beach && z - size / 2 < -1) continue;
                var litter = patch.Layer == Layer.Dry || j % 3 == 0;
                yield return new(litter ? _land.Art.Litter : _land.Art.Tuft, x, z, size,
                    _land.Sample(15, n, 3) * MathF.Tau, false, Pressed: true);
            }
        }
    }

    /// <summary>RGB8, with independent channels for contact, shelter and dry litter. Only rasterise on entry.</summary>
    public byte[] Raster()
    {
        var pixels = new byte[Width * Height * 3];
        foreach (var patch in _patches)
        {
            var left = Math.Max(0, SampleAt(patch.X - patch.Radius));
            var right = Math.Min(Width - 1, SampleAt(patch.X + patch.Radius));
            for (var x = left; x <= right; x++)
            {
                var dx = WorldAt(x) - patch.X;
                var centre = patch.Z + dx * patch.Slope;
                var top = Math.Max(0, SampleAt(centre - patch.Depth));
                var bottom = Math.Min(Height - 1, SampleAt(centre + patch.Depth));
                var u = dx / patch.Radius;
                for (var z = top; z <= bottom; z++)
                {
                    var v = (WorldAt(z) - centre) / patch.Depth;
                    var value = Math.Max(0, 1 - u * u - v * v);
                    var index = (z * Width + x) * 3 + (int)patch.Layer;
                    pixels[index] = Math.Max(pixels[index], (byte)(255 * value));
                }
            }
        }
        return pixels;
    }

    private static int SampleAt(float p) => (int)((p + Margin) * Density);
    private static float WorldAt(int i) => (i + 0.5f) / Density - Margin;
}
