using System.Buffers;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class AdventureMapView
{
    // One candidate per ground square, always owned by that square's chunk (ADR-622).
    // Only the steep face gets extra geometry. The top stays below the playable lip.
    private const int LedgeSides = 6;
    private readonly record struct Ledge(Vector3 Point, Vector3 Outward, float Top, float Foot, uint Seed,
        float Scale = 1f, int Sides = LedgeSides);

    private GroundSurface CliffLedges(GroundSurface ground, float sea)
    {
        var ledges = new List<Ledge>();
        for (var t = 0; t < ground.IndexCount; t += 12)
        {
            var centre = ground.Indices[t + 2];
            var point = ground.Vertices[centre];
            var normal = ground.Normals[centre];
            if (normal.Y > 0.47f || point.Y < sea - 0.35f)
            {
                continue;
            }

            var seed = LedgeSeed(point);
            if ((seed & 255) < 48)
            {
                continue;
            }

            var high = point.Y;
            var low = point.Y;
            for (var corner = 0; corner < 12; corner += 3)
            {
                var y = ground.Vertices[ground.Indices[t + corner]].Y;
                high = Math.Max(high, y);
                low = Math.Min(low, y);
            }

            if (high - low > 0.52f && high > sea + 0.16f)
            {
                var outward = new Vector3(normal.X, 0f, normal.Z).Normalized();
                if (ground.Profile?[centre] is { Y: > 0.2f, X: > 0.3f and < 0.7f } profile)
                {
                    // A shelf on the upper half of the lip can reach down into the surf.
                    point += outward * Math.Clamp((0.5f - profile.X) * 2f, -0.15f, 0.18f);
                    low = Math.Min(low, sea);
                    if ((seed & 255) > 160)
                    {
                        // Loose fragments break the otherwise straight junction with the water.
                        var basePoint = point + (outward * 0.26f);
                        var across = new Vector3(outward.Z, 0, -outward.X);
                        ledges.Add(new(basePoint - (across * 0.12f), outward, sea + 0.11f, sea - 0.16f, seed >> 1, 0.58f));
                        ledges.Add(new(basePoint + (across * 0.09f), outward, sea + 0.05f, sea - 0.13f, ~seed, 0.34f));
                        if ((seed & 255) > 243)
                        {
                            var stack = point + (outward * (0.72f + (0.38f * (seed >> 24) / 255f)));
                            var tile = MapSpace.ToMap(stack, _level);
                            if (_map!.Contains(tile) && _map.GetTerrain(tile) == TerrainType.Water)
                            {
                                var tip = Math.Min(high - 0.08f, sea + 0.22f + (0.34f * ((seed >> 16) & 255) / 255f));
                                ledges.Add(new(stack, outward, tip, sea - 0.24f, seed >> 2, 0.87f));
                                ledges.Add(new(stack + (across * 0.19f), outward, sea + 0.10f, sea - 0.16f, ~seed, 0.54f));
                            }
                        }
                    }
                }

                var crown = float.Lerp(Math.Max(low, sea), high, 0.17f + (0.72f * ((seed >> 8) & 255) / 255f));
                // Shorter rock faces keep their rim and shoulder with one fewer radial segment (ADR-847).
                var tileAtFace = MapSpace.ToMap(point, _level);
                var rock = _map!.Contains(tileAtFace) && _map.GetTerrain(tileAtFace) == TerrainType.Rock;
                ledges.Add(new(point, outward, crown, low - 0.14f, seed, Sides: rock ? 5 : LedgeSides));
            }
        }

        if (ledges.Count == 0)
        {
            return ground;
        }

        return WithLedges(ground, ledges, sea);
    }

    private static uint LedgeSeed(Vector3 point)
    {
        var x = Mathf.RoundToInt(point.X * Subdivisions);
        var z = Mathf.RoundToInt(point.Z * Subdivisions);
        var seed = unchecked((uint)((x * 374761393) + (z * 668265263)));
        seed = unchecked((seed ^ (seed >> 13)) * 1274126177u);
        return seed ^ (seed >> 16);
    }

    private static GroundSurface WithLedges(GroundSurface ground, List<Ledge> ledges, float sea)
    {
        var sidesTotal = 0;
        foreach (var ledge in ledges) sidesTotal += ledge.Sides;
        var count = ground.VertexCount + ledges.Count + (3 * sidesTotal);
        var indexCount = ground.IndexCount + (sidesTotal * 15);
        var vertices = ArrayPool<Vector3>.Shared.Rent(count);
        var normals = ArrayPool<Vector3>.Shared.Rent(count);
        var profile = ArrayPool<Vector2>.Shared.Rent(count);
        var indices = ArrayPool<int>.Shared.Rent(indexCount);
        Array.Copy(ground.Vertices, vertices, ground.VertexCount);
        Array.Copy(ground.Normals, normals, ground.VertexCount);
        Array.Copy(ground.Indices, indices, ground.IndexCount);
        if (ground.Profile is { } coast)
        {
            Array.Copy(coast, profile, ground.VertexCount);
        }
        else
        {
            Array.Clear(profile, 0, ground.VertexCount);
        }

        var used = ground.VertexCount;
        var next = ground.IndexCount;
        Return(ground);
        foreach (var ledge in ledges)
        {
            var sides = ledge.Sides;
            // Keep each foot rooted in its parent cliff or below the waterline.
            var outward = ledge.Outward;
            var across = new Vector3(outward.Z, 0f, -outward.X);
            var grain = (ledge.Seed >> 24) / 255f;
            var submerged = ledge.Foot < sea;
            var (width, rimScale, shoulder, slope) = ((ledge.Seed >> 12) & 3) switch
            {
                0 => (1.13f, 0.9f, 1f, 0.29f), // broad, flat bed
                1 => (0.8f, 0.24f, submerged ? 0.54f : 0.68f, 0.83f), // spire
                2 when submerged => (0.93f, 0.82f, 0.89f, 0.35f), // sea stack
                _ => (1f, 0.71f, 1f, 1f),
            };
            var span = (0.22f + (0.31f * grain)) * ledge.Scale * width;
            var depth = (0.16f + (0.19f * ((ledge.Seed >> 16) & 255) / 255f)) * ledge.Scale;
            var lean = ((ledge.Seed & 255) / 255f) - 0.6f;
            var crown = (ledge.Point with { Y = ledge.Top }) + (across * (lean * 0.28f * ledge.Scale));
            var up = (Vector3.Up + (((outward * (0.18f + (0.40f * grain))) + (across * lean)) * slope)).Normalized();
            var cap = used;
            Add(crown, up);
            for (var i = 0; i < sides; i++)
            {
                var angle = ((i + grain) * Mathf.Tau) / sides;
                var radial = (across * MathF.Cos(angle)) + (outward * MathF.Sin(angle));
                var chip = 0.72f + (0.51f * ((ledge.Seed >> (5 * i)) & 31) / 31f);
                var rim = ((across * (span * MathF.Cos(angle))) + (outward * (depth * MathF.Sin(angle)))) * chip;
                var tilt = Vector3.Down * rim.Dot(up);
                Add(crown + ((rim + tilt) * rimScale), (up + (radial * 0.35f)).Normalized());
                var drop = Math.Min(0.08f * ledge.Scale / shoulder, (ledge.Top - ledge.Foot) * 0.55f);
                Add(crown + (rim * shoulder) + (tilt * 0.65f * shoulder) + (Vector3.Down * drop), (radial + (Vector3.Up * 0.29f)).Normalized());
                var baseCentre = ledge.Point with { Y = ledge.Foot };
                var foot = submerged ? (rim * 1.14f) + (outward * (0.065f * ledge.Scale)) : (rim * 0.62f) - (outward * 0.15f);
                Add(baseCentre + foot, radial);
                var a = cap + 1 + (3 * i);
                var b = cap + 1 + (3 * ((i + 1) % sides));
                foreach (var index in (ReadOnlySpan<int>)[cap, a, b, a, a + 1, b, b, a + 1, b + 1, a + 1, a + 2, b + 1, b + 1, a + 2, b + 2])
                {
                    indices[next++] = index;
                }
            }

            void Add(Vector3 position, Vector3 normal)
            {
                vertices[used] = position;
                normals[used] = normal;
                profile[used++] = new Vector2(grain, -1f); // exposed stone even on the crown
            }
        }

        return new GroundSurface(vertices, normals, used, indices, next, profile);
    }
}
