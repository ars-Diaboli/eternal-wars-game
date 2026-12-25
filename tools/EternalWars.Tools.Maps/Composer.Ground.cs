using EternalWars.Core.Domain.Map;

namespace EternalWars.Tools.Maps;

/// <summary>The ground: shapes with noisy edges laid over each other, the later over the earlier.</summary>
internal sealed partial class Composer
{
    /// <summary>The whole level in one terrain.</summary>
    public void Fill(TerrainType terrain) => Paint(terrain, null, _ => true);

    /// <summary>An oval of ground; <paramref name="rough"/> is how far its edge strays, as a share of its radius.</summary>
    public void Blob(TerrainType terrain, double x, double y, double rx, double ry, double rough = 0.35, TerrainType[]? on = null)
    {
        var seed = Part($"blob {terrain} {x} {y} {rx} {ry}");
        Paint(terrain, on, p => Oval(p, x, y, rx, ry) + (rough * 2 * (Noise.At(p.X, p.Y, Math.Max(4, Math.Min(rx, ry)), seed) - 0.5)) < 1);
    }

    /// <summary>A strip of ground along a line through the points, <paramref name="width"/> tiles wide: a ridge, a valley, a stretch of water.</summary>
    public void Band(TerrainType terrain, double width, (double X, double Y)[] points, double rough = 0.5, TerrainType[]? on = null)
    {
        var seed = Part($"band {terrain} {points[0]} {points[^1]} {width}");
        Paint(terrain, on, p =>
        {
            // The line itself wanders, so that a ridge drawn with three points does not run straight between them.
            var bend = Math.Max(1.5, width * 0.6);
            var x = p.X + (bend * 2 * (Noise.At(p.X, p.Y, 13, seed) - 0.5));
            var y = p.Y + (bend * 2 * (Noise.At(p.X, p.Y, 13, seed + 77) - 0.5));
            return Away(x, y, points) < width / 2 * (1 + (rough * 2 * (Noise.At(p.X, p.Y, 5, seed + 99) - 0.5)));
        });
    }

    /// <summary>
    /// Patches of ground in the terrains of <paramref name="on"/>: <paramref name="share"/> of their tiles, in clumps about
    /// <paramref name="scale"/> tiles across, everywhere or inside an oval.
    /// </summary>
    public void Patches(TerrainType terrain, double share, double scale, TerrainType[] on, (double X, double Y, double Rx, double Ry)? within = null)
    {
        var seed = Part($"patches {terrain} {share} {scale} {within}");
        var tiles = Tiles()
            .Where(p => on.Contains(Ground(p)) && (within is not { } oval || Oval(p, oval.X, oval.Y, oval.Rx, oval.Ry) < 1))
            .OrderByDescending(p => Noise.At(p.X, p.Y, scale, seed)).ToList();
        foreach (var p in tiles.Take((int)(tiles.Count * share)))
        {
            Set(p, terrain);
        }
    }

    /// <summary>A rim of <paramref name="terrain"/> about <paramref name="width"/> tiles wide around every tile of <paramref name="around"/>: a beach, a scree.</summary>
    public void Rim(TerrainType terrain, TerrainType around, double width, TerrainType[]? on = null, double rough = 0.6)
    {
        var seed = Part($"rim {terrain} {around} {width}");
        var away = Distances(p => Ground(p) == around);
        Paint(terrain, on, p => Ground(p) != around && away[p.X, p.Y] <= width * (1 + (rough * 2 * (Noise.At(p.X, p.Y, 5, seed) - 0.5))));
    }

    /// <summary>A rim along the map's edge.</summary>
    public void Border(TerrainType terrain, double width, double rough = 0.7, TerrainType[]? on = null)
    {
        var seed = Part($"border {terrain} {width}");
        Paint(terrain, on, p => Math.Min(Math.Min(p.X, p.Y), Math.Min(Width - 1 - p.X, Height - 1 - p.Y)) + 0.5
                                < width * (1 + (rough * 2 * (Noise.At(p.X, p.Y, 9, seed) - 0.5))));
    }

    /// <summary>Lone tiles and nicks of water and rock taken off, so that no coast or cliff is one tile wide by accident.</summary>
    public void Tidy()
    {
        foreach (var hard in new[] { TerrainType.Rock, TerrainType.Water })
        {
            foreach (var p in Tiles().Where(p => Ground(p) == hard).ToList())
            {
                var around = Around(p).Where(Contains).Select(Ground).ToList();
                if (around.Count(t => t == hard) <= 2)
                {
                    Set(p, around.Where(t => t != hard).GroupBy(t => t).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key);
                }
            }
        }
    }

    private void Paint(TerrainType terrain, TerrainType[]? on, Func<MapPosition, bool> inside)
    {
        foreach (var p in Tiles().Where(p => (on is null || on.Contains(Ground(p))) && inside(p)).ToList())
        {
            Set(p, terrain);
        }
    }

    private static double Oval(MapPosition p, double x, double y, double rx, double ry) => Math.Sqrt(Square((p.X - x) / rx) + Square((p.Y - y) / ry));

    private static double Square(double v) => v * v;

    /// <summary>How far a point is from the line through the points.</summary>
    private static double Away(double x, double y, (double X, double Y)[] points)
    {
        var best = points.Length == 1 ? Math.Sqrt(Square(x - points[0].X) + Square(y - points[0].Y)) : double.MaxValue;
        for (var i = 1; i < points.Length; i++)
        {
            var (ax, ay) = points[i - 1];
            var (dx, dy) = (points[i].X - ax, points[i].Y - ay);
            var along = Math.Clamp((((x - ax) * dx) + ((y - ay) * dy)) / Math.Max(1e-9, Square(dx) + Square(dy)), 0, 1);
            best = Math.Min(best, Math.Sqrt(Square(x - ax - (along * dx)) + Square(y - ay - (along * dy))));
        }

        return best;
    }

    /// <summary>Every tile's distance to the nearest tile that <paramref name="source"/> names, diagonals 1.4.</summary>
    private double[,] Distances(Func<MapPosition, bool> source)
    {
        var away = new double[Width, Height];
        var queue = new PriorityQueue<MapPosition, double>();
        foreach (var p in Tiles())
        {
            away[p.X, p.Y] = double.MaxValue;
            if (source(p))
            {
                away[p.X, p.Y] = 0;
                queue.Enqueue(p, 0);
            }
        }

        while (queue.TryDequeue(out var p, out var at))
        {
            if (at > away[p.X, p.Y])
            {
                continue;
            }

            foreach (var next in Around(p).Where(Contains))
            {
                var cost = at + (next.X != p.X && next.Y != p.Y ? 1.4 : 1);
                if (cost < away[next.X, next.Y])
                {
                    away[next.X, next.Y] = cost;
                    queue.Enqueue(next, cost);
                }
            }
        }

        return away;
    }
}
