using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Generation;

/// <summary>Distort the plane shared by all zones before assigning tiles (ADR-597).</summary>
internal static class ZoneContours
{
    public static (double X, double Y)[]? Create(int size, int zones, TemplateSymmetry symmetry, GameRandom random)
    {
        if (zones < 2)
        {
            return null;
        }

        var points = new (double X, double Y)[size * size];
        var order = MapTemplate.Order(symmetry);
        // A broad bend spans about half a zone. Smaller bends break up long runs without per-tile jitter.
        var span = Math.Clamp((int)(0.46 * size / Math.Sqrt(zones)), 7, 27);
        var fine = Math.Max(4, span * 2 / 5);
        var broadX = new ValueNoise(random, size, size, span);
        var broadY = new ValueNoise(random, size, size, span);
        var fineX = new ValueNoise(random, size, size, fine);
        var fineY = new ValueNoise(random, size, size, fine);
        var scale = Math.Min(1, size / (2.5 * span)) / Math.Sqrt(order);
        for (var i = 0; i < points.Length; i++)
        {
            int x = i % size, y = i / size;
            var dx = scale * ((0.27 * span * broadX.At(x, y)) + (0.15 * fine * fineX.At(x, y)));
            var dy = scale * ((0.27 * span * broadY.At(x, y)) + (0.15 * fine * fineY.At(x, y)));
            // Accumulate each vector in all its images. This keeps both sides of a mirror seam smooth.
            for (var step = 0; step < order; step++)
            {
                ref var point = ref points[(y * size) + x];
                point.X += dx;
                point.Y += dy;
                (x, y) = ZoneLayout.Image(symmetry, x, y, size);
                (dx, dy) = symmetry switch
                {
                    TemplateSymmetry.Vertical => (-dx, dy),
                    TemplateSymmetry.Horizontal => (dx, -dy),
                    TemplateSymmetry.Diagonal => (dy, dx),
                    TemplateSymmetry.HalfTurn => (-dx, -dy),
                    TemplateSymmetry.QuarterTurn => (-dy, dx),
                    _ => (dx, dy),
                };
            }
        }

        // Taper only the component across the map edge, leaving the coast free to slide along it.
        for (var i = 0; i < points.Length; i++)
        {
            var (dx, dy) = points[i];
            points[i] = (Bend(i % size, dx), Bend(i / size, dy));
        }

        return points;

        double Bend(int tile, double offset)
        {
            var at = tile + 0.5;
            return at + (offset * Math.Min(1, Math.Min(at, size - at) / (0.65 * span)));
        }
    }
}
