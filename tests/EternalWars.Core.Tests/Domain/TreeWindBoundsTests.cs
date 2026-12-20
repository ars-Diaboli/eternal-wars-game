using System.Numerics;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class TreeWindBoundsTests
{
    [Fact]
    public void EmptyCornersDoNotTravelWithARotatedCrown()
    {
        var crown = new TreeWindBounds(new(-1, 0, -1), new(2), 5.4f, 1.65f);
        Vector3[] points = [new(0, 0, 0), new(1, 1, 0), new(-1, 1, 0), new(0, 1, 1), new(0, 1, -1), new(0, 2, 0)];
        foreach (var point in points) crown.Include(point, 0, 2, 0.02f);

        var x = Vector3.Normalize(new Vector3(1, 0, 1));
        var z = Vector3.Normalize(new Vector3(-1, 0, 1));
        var (low, high) = crown.Fit(x, Vector3.UnitY, z);
        // A rotated square would reach sqrt(2) even before wind and rider sway.
        Assert.InRange(high.X, 0.77f, 0.78f);
        Assert.InRange(high.Z, 0.74f, 0.75f);
        Assert.Equal(-high.X, low.X, 5);
        Assert.Equal(-high.Z, low.Z, 5);
        Assert.Equal(0f, low.Y);
        Assert.Equal(2f, high.Y);
    }

    [Fact]
    public void BothSurfacesFitAtEveryRiderDistanceAndWindExtreme()
    {
        var bounds = new TreeWindBounds(new(-1, -1, -1), new(2, 4, 2), 5.4f, 1.65f);
        (Vector3 Vertex, float Base, float Height, float Sway)[] points =
        [
            (new(0, -1, 0), -1, 4, 0.01f), (new(0, 2, 0), -1, 4, 0.01f),
            (new(0.8f, 2.6f, -0.75f), 1, 2, -0.08f), (new(1, 3, -1), 1, 2, -0.08f),
            (new(-1, 2.5f, 1), 1, 2, -0.08f),
        ];
        foreach (var p in points) bounds.Include(p.Vertex, p.Base, p.Height, p.Sway);
        // Nonuniform, tilted and mirrored. Both deformations act along world axes.
        Vector3 x = new(-1, 0, 0.4f), y = new(0.1f, 2, -0.2f), z = new(0.3f, 0.1f, 1.5f);
        var (low, high) = bounds.Fit(x, y, z);
        foreach (var p in points)
        {
            var at = (p.Vertex.X * x) + (p.Vertex.Y * y) + (p.Vertex.Z * z);
            var h = Math.Clamp((p.Vertex.Y - p.Base) / p.Height, 0, 1);
            var bend = Math.Abs(p.Sway) * p.Height * h * h * y.Length();
            for (var i = 0; i <= 110; i++)
            {
                var radius = i / 100f;
                var t = Math.Clamp((radius * radius) - 0.18f, 0, 1);
                var rider = radius * (1 - (t * t * (3 - (2 * t)))) * 1.65f * 1.8f;
                var reach = bend * new Vector3((5.4f * 0.912f) + rider, 0, (5.4f * 0.410f) + rider);
                Assert.True(Vector3.LessThanOrEqualAll(low - new Vector3(1e-5f), at - reach));
                Assert.True(Vector3.GreaterThanOrEqualAll(high + new Vector3(1e-5f), at + reach));
            }
        }
    }
}
