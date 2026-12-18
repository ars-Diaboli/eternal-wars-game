using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Road excavation and surfacing in tile space, independent of movement and picking (ADR-600).</summary>
internal sealed class RoadBed
{
    private readonly PathDistances _samples = new();

    private readonly Dictionary<System.Numerics.Vector2, RoadType> _ends = [];

    public PathCurves.Layout Layout { get; private set; } = new([], []);

    public bool Visible { get; set; } = true;

    public static Vector2 Bend(Vector2 point)
    {
        var bent = PathCurves.BendRoad(new(point.X, point.Y));
        return new Vector2(bent.X, bent.Y);
    }

    public void Lay(AdventureMap map, int level)
    {
        Layout = PathCurves.Roads(map, level);
        _samples.Clear();
        _ends.Clear();
        foreach (var piece in Layout.Pieces)
        {
            var kind = map.GetRoad(new MapPosition(piece.X, piece.Y, level));
            Join(piece.Points[0], kind);
            Join(piece.Points[^1], kind);
            foreach (var p in piece.Points)
            {
                _samples.Stamp(Bend(new Vector2(p.X, p.Y)), 0);
            }
        }

        foreach (var (x, y) in Layout.Nodes)
        {
            var links = PathLinks.Roads(map, new MapPosition(x, y, level));
            _samples.Stamp(Bend(new Vector2(x, y)), Junction(links) ? 0.095f : 0);
        }
    }

    // Each half uses the same cross-section at the seam, including across chunk boundaries.
    private void Join(System.Numerics.Vector2 point, RoadType kind)
    {
        _ends[point] = _ends.TryGetValue(point, out var other) && other != kind ? RoadType.None : kind;
    }

    public RoadType Profile(PathCurves.Piece piece, int index, RoadType kind) =>
        index == 0 || index == piece.Points.Count - 1 ? _ends[piece.Points[index]] : kind;

    public static bool Junction(int links) => System.Numerics.BitOperations.PopCount((uint)links) >= 3;

    public float Distance(Vector2 at) => _samples.Distance(at);

    public float Coverage(Vector2 at) => Visible ? 1 - Mathf.SmoothStep(0.105f, 0.36f, Distance(at)) : 0;

    public float Cut(Vector2 at) => 0.078f * Coverage(at);

    // Sample the same four tiles for windblown cover and ground moisture on both sides of
    // a chunk seam. Moisture reaches past the cut of the channel and fades up both banks.
    public static (Color Region, float Bank) Region(AdventureMap map, int level, Vector2 p, bool rivers)
    {
        var x = Mathf.FloorToInt(p.X);
        var y = Mathf.FloorToInt(p.Y);
        var top = Blend(At(x, y), At(x + 1, y), p.X - x);
        var bottom = Blend(At(x, y + 1), At(x + 1, y + 1), p.X - x);
        return Blend(top, bottom, p.Y - y);

        static (Color, float) Blend((Color Region, float Bank) a, (Color Region, float Bank) b, float t) =>
            (a.Region.Lerp(b.Region, t), Mathf.Lerp(a.Bank, b.Bank, t));

        (Color, float) At(int i, int j)
        {
            var tile = new MapPosition(Math.Clamp(i, 0, map.Width - 1), Math.Clamp(j, 0, map.Height - 1), level);
            var region = map.GetTerrain(tile) switch
            {
                TerrainType.Sand or TerrainType.Beach => new Color(1, 0, 0, 0),
                TerrainType.Snow or TerrainType.Ice => new Color(0, 1, 0, 0),
                TerrainType.Lava or TerrainType.Subterranean => new Color(0, 0, 1, 0),
                TerrainType.Swamp => new Color(0, 0, 0, 1),
                _ => default,
            };
            var bank = !rivers ? 0f : map.GetRiver(tile) switch
            {
                RiverType.Clear => 0.86f,
                RiverType.Muddy => 1f,
                RiverType.Icy => 0.47f,
                _ => 0f,
            };
            return (region, bank);
        }
    }

    public static float Surface(RoadType kind, Vector2 tile, float radius, float swamp, out float mud)
    {
        var centre = 1 - Mathf.SmoothStep(0, 0.32f, radius);
        var rut = 1 - Mathf.SmoothStep(0, 0.062f, Math.Abs(radius - 0.105f));
        var hollows = Mathf.Sin((tile.X * 4.7f) + tile.Y) * Mathf.Cos((tile.Y * 6.1f) - tile.X);
        mud = kind == RoadType.Dirt ? Mathf.SmoothStep(0.49f - (swamp * 0.48f), 0.92f, hollows) : 0;
        return kind switch
        {
            RoadType.None => 0.031f * centre, // intermediate height at a change of paving
            RoadType.Dirt => -0.024f * rut - (0.012f * mud),
            RoadType.Gravel => (0.083f * centre) - (0.01f * rut),
            _ => (0.066f + (0.012f * Mathf.Sin(tile.X * 31) * Mathf.Cos(tile.Y * 34))) * centre,
        };
    }
}
