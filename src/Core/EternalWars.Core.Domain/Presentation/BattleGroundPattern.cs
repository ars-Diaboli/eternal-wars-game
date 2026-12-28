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
    // Centre at the left edge of the board and rise per metre, also used for the rail bed.
    public (float Z, float Slope) LandmarkTrail { get; }

    private enum Layer { Foot, Shelter, Dry }
    private readonly record struct Patch(float X, float Z, float Radius, float Depth, float Slope, Layer Layer, float Bend = 0)
    {
        // Keep the scatter and the stain on the same curved centreline.
        public float Centre(float dx, float u) => Z + dx * Slope + Bend * u * u;
    }

    // Length and breadth scale the meadow swathes. A small spread keeps neighbouring
    // streaks parallel in flowing water, drifting snow and windblown sand.
    private readonly record struct Shape(float Length, float Breadth, float Spread, float Bend);

    private static Shape Swath(TerrainType terrain, bool dry) => terrain switch
    {
        TerrainType.Dirt => dry ? new(0.90f, 0.45f, 1.15f, 0.66f) : new(0.85f, 1.18f, 1, 0.28f),
        TerrainType.Highlands => new(0.94f, 1.07f, 0.68f, 0.62f),
        TerrainType.Snow => new(1.21f, dry ? 0.60f : 1.02f, 0.26f, 0.43f),
        TerrainType.Ice => new(1.22f, dry ? 0.28f : 0.68f, 0.17f, 0.22f),
        TerrainType.Tundra => new(1.32f, 0.74f, 0.32f, 0.50f),
        TerrainType.StoneCircles => new(0.74f, 0.86f, 0.62f, 0.43f),
        TerrainType.Rough => new(1.34f, 0.62f, 0.27f, 0.15f),
        TerrainType.Wasteland => new(0.73f, 0.79f, 1.24f, 0.51f),
        TerrainType.Sand => new(1.55f, 0.64f, 0.14f, 0.70f),
        TerrainType.Beach => new(1.28f, 0.56f, 0.16f, 0.44f),
        TerrainType.Swamp => dry ? new(1.22f, 0.68f, 0.50f, 1.18f) : new(0.78f, 1.12f, 0.76f, 0.72f),
        TerrainType.ShallowWater => new(1.56f, 0.47f, 0.18f, 0.73f),
        TerrainType.CursedLands => new(0.82f, 0.84f, 0.98f, 0.62f),
        TerrainType.Lava => new(1.24f, dry ? 0.38f : 1.03f, 0.52f, 0.98f),
        TerrainType.Subterranean => new(1.04f, 0.53f, 1.52f, 0.28f),
        TerrainType.CoalMine => new(1.04f, 0.58f, 0.38f, 0.15f),
        TerrainType.RockyGround => new(0.86f, 0.62f, 0.46f, 0.12f),
        _ => new(1, 1, 1, 0),
    };

    internal BattleGroundPattern(BattleLandscape land, float width, float depth, IReadOnlyList<BattleObstacle> obstacles)
    {
        _land = land;
        Width = (int)((width + 2 * Margin) * Density);
        Height = (int)((depth + 2 * Margin) * Density);
        _end = land.Fort > 0 ? (SiegeRules.WallX - SiegeRules.MoatColumns) * BattleLandscape.CellSize : width + 3;
        var terrain = land.Terrain;
        var forest = terrain == TerrainType.ForestFloor;
        var slope = land.Sample(13, 0, 0) * 0.8f - 0.4f;
        if (terrain == TerrainType.Beach) slope = 0;
        if (terrain is TerrainType.RockyGround or TerrainType.Highlands) slope = MathF.CopySign(0.64f, slope);

        // Interrupted swathes running across the last rank. In a clearing more of the
        // moss reaches in from the canopy. Dry litter gathers in longer streaks.
        for (var i = 0; i < SwathCount; i++)
        {
            var x = (i % 6 + land.Sample(14, i, 0)) * (_end + 3) / 6 - 3;
            var z = (i / 6 + land.Sample(14, i, 1)) * (depth + 6) / 6 - 3;
            var dry = (i + (int)(land.Sample(14, i / 6, 5) * 3)) % 3 == 1;
            var radius = (dry ? 2.4f : 1.4f) + land.Sample(14, i, 2) * 1.55f;
            var across = (forest && !dry ? 1.7f : 0.73f) + land.Sample(14, i, 3) * 0.94f;
            var shape = Swath(terrain, dry);
            var direction = slope + land.Sample(14, i, 4) * shape.Spread - 0.5f * shape.Spread;
            var bend = (land.Sample(14, i, 6) * 2 - 1) * shape.Bend;
            if (terrain == TerrainType.Beach && i < 6)
            {
                // Broken pebble strand just above the surf. Marram starts inland.
                _patches.Add(new(x, -0.56f + land.Sample(14, i, 1) * 0.44f, radius * 0.76f,
                    0.34f, direction * 0.12f, Layer.Dry, bend));
                continue;
            }
            _patches.Add(new(x, z, radius * shape.Length, across * shape.Breadth, direction,
                dry ? Layer.Dry : Layer.Shelter, bend));
        }

        if (terrain is TerrainType.CoalMine or TerrainType.CursedLands or TerrainType.Subterranean or TerrainType.Lava)
        {
            var rise = (land.Sample(13, 1, 0) - 0.5f) * (terrain == TerrainType.CoalMine ? 0.32f : 0.74f);
            LandmarkTrail = (land.LandmarkZ - BattleLandscape.LandmarkX * rise, rise);
            AddLandmarkTrail(terrain);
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
            // A boulder traps a longer tail of powder than the drifts on open ground.
            var lee = Swath(terrain, false);
            if (terrain is TerrainType.Snow or TerrainType.Ice)
                lee = lee with { Length = terrain == TerrainType.Ice ? 1.64f : 1.48f };
            var scour = Swath(terrain, true);
            var offset = lee.Length - 1;
            _patches.Add(new(x + rx + offset, z + 0.18f + offset * slope, rx + 1.2f * lee.Length,
                rz + 0.68f * lee.Breadth, slope, Layer.Shelter, lee.Bend * 0.55f));
            _patches.Add(new(x - rx, z + rz, rx + 0.55f * scour.Length, 0.54f * Math.Max(0.5f, scour.Breadth),
                scour.Spread < 0.5f ? slope : -slope, Layer.Dry, -scour.Bend * 0.45f));
        }
    }

    private void AddLandmarkTrail(TerrainType terrain)
    {
        // Follow the landmark apron into the first few ranks in broken lengths.
        // Haul ruts run in pairs. A chapel has a wider, wandering approach.
        var ruts = terrain == TerrainType.CoalMine;
        var path = terrain == TerrainType.CursedLands;
        var (start, slope) = LandmarkTrail;
        for (var i = 0; i < 4; i++)
        {
            var distance = 1.1f + i * 1.84f;
            var x = BattleLandscape.LandmarkX + distance;
            var z = start + x * slope;
            var radius = 0.95f + _land.Sample(13, i, 1) * 0.78f;
            if (ruts)
            {
                _patches.Add(new(x, z - 0.31f, radius, 0.16f, slope, Layer.Dry));
                _patches.Add(new(x, z + 0.31f, radius, 0.16f, slope, Layer.Dry));
            }
            else
            {
                var bend = _land.Sample(13, i, 2) - 0.5f;
                _patches.Add(new(x, z - bend, radius, path ? 0.56f : 0.36f,
                    slope, path ? Layer.Dry : Layer.Shelter, bend));
            }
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
            // Loose stones collect on the strand or at cover. Leave open dunes and
            // the dry beach to the material so individual chips don't read as dots.
            if (_land.Terrain == TerrainType.Beach && i is >= 6 and < SwathCount) continue;
            if (patch.Layer == Layer.Foot) continue;
            var count = patch.Layer == Layer.Dry ? 6 : leafy ? 12
                : _land.Terrain is TerrainType.Dirt or TerrainType.Tundra or TerrainType.Highlands or TerrainType.Swamp ? 9 : 6;
            for (var j = 0; j < (sparse ? count / 3 : count); j++)
            {
                var n = i * 12 + j;
                var cluster = i * 4 + j / 3;
                var along = (_land.Sample(16, cluster, 0) - 0.5f) * 1.28f + (_land.Sample(15, n, 0) - 0.5f) * 0.36f;
                if (i >= SwathCount && BattleBiome.Bright(_land.Terrain))
                    along = along * 0.55f + (patch.Layer == Layer.Shelter ? -0.24f : 0.20f);
                var dx = along * patch.Radius;
                var across = ((_land.Sample(16, cluster, 1) - 0.5f) * 0.84f + (_land.Sample(15, n, 1) - 0.5f) * 0.40f) * (1 - along * along);
                var x = patch.X + dx;
                var z = patch.Centre(dx, along) + across * patch.Depth;
                if (x > _end - 0.24f || _land.Fits(x, z, 0.50f)) continue;
                if (_land.Terrain == TerrainType.Sand && i < SwathCount &&
                    z > 1 && z < BattleState.Height * BattleLandscape.CellSize - 1) continue;
                var size = (0.16f + 0.21f * _land.Sample(15, n, 2)) * (1 - 0.4f * Math.Abs(along));
                if (!leafy) size *= BattleBiome.Bright(_land.Terrain) ? 0.65f : 0.80f;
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
                var u = dx / patch.Radius;
                var centre = patch.Centre(dx, u);
                var top = Math.Max(0, SampleAt(centre - patch.Depth));
                var bottom = Math.Min(Height - 1, SampleAt(centre + patch.Depth));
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
