using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One opaque scenery surface per path layer and chunk. Only map coordinates seed its cosmetic variation.</summary>
internal sealed partial class PathScenery(AdventureMap map, int level, RiverBed bed, RoadBed roads,
    IReadOnlySet<MapPosition> homes)
{
    private readonly HashSet<(int, int)> _seen = [];
    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colours = [];
    private uint _seed;
    private Color _stone;
    private bool _wet;

    private float Next()
    {
        _seed = unchecked((_seed * 1664525u) + 1013904223u);
        return (_seed >> 8) / 16777216f;
    }

    private void Region(MapPosition tile)
    {
        _seed = RiverBed.Seed(tile.X, tile.Y);
        var terrain = map.GetTerrain(tile);
        var kind = map.GetRiver(tile);
        _wet = kind is RiverType.Clear or RiverType.Muddy &&
            terrain is TerrainType.Grass or TerrainType.ForestFloor or TerrainType.Swamp or TerrainType.Dirt;
        _stone = kind switch
        {
            RiverType.Icy => new Color("abc2ca"),
            RiverType.Lava => new Color("473636"),
            _ => terrain switch
            {
                TerrainType.Sand or TerrainType.Beach or TerrainType.Rough => new Color("b28a60"),
                TerrainType.Snow or TerrainType.Ice => new Color("9ba9b3"),
                TerrainType.Lava or TerrainType.Subterranean => new Color("65544a"),
                _ => new Color("897e69"),
            },
        };
    }

    public void Shoulder(PathCurves.Piece piece)
    {
        if (!_seen.Add((piece.X, piece.Y)))
        {
            return;
        }

        var tile = new MapPosition(piece.X, piece.Y, level);
        if (bed.Visible && roads.Visible && bed.Course(tile.X, tile.Y) is { } river &&
            BridgeSites.Fit(map, tile, piece, river, homes) is { } span)
        {
            Bridge(span, tile);
            return;
        }

        Region(tile);
        var terrain = map.GetTerrain(tile);
        if (roads.Visible && Roadside(tile, piece, terrain == TerrainType.Snow))
        {
            return;
        }

        var j = piece.Points.Count / 2;
        var centre = new Vector2(piece.Points[j].X, piece.Points[j].Y);
        var tangent = new Vector2(piece.Tangents[j].X, piece.Tangents[j].Y);
        var side = new Vector2(-tangent.Y, tangent.X) * (Next() < 0.5f ? -1 : 1);
        var at = RoadBed.Bend(centre + (side * (0.285f + (Next() * 0.065f))));
        if (bed.Distance(at) < 0.55f || roads.Distance(at) < 0.22f || Next() < 0.21f)
        {
            return;
        }

        for (var i = 0; i < 5; i++)
        {
            var p = at + (tangent * (Next() - 0.5f) * 0.37f) + (side * (Next() - 0.5f) * 0.092f);
            var radius = 0.013f + (Next() * 0.033f);
            Stone(p, radius, radius * 0.76f);
        }

        if (terrain is not (TerrainType.Grass or TerrainType.Dirt or TerrainType.ForestFloor or TerrainType.Swamp or TerrainType.Highlands))
        {
            return;
        }

        var leaf = terrain == TerrainType.Swamp ? new Color("658045") : new Color("909044");
        var size = 0.055f + (Next() * 0.084f);
        for (var i = 0; i < 10; i++)
        {
            var basePoint = Ground(at + (tangent * (Next() - 0.5f) * 0.17f)) - (Vector3.Up * 0.012f);
            var direction = Vector2.Right.Rotated(Next() * Mathf.Tau);
            var tip = basePoint + new Vector3(direction.X * 0.056f, size * (0.55f + (Next() * 0.6f)), direction.Y * 0.056f);
            var half = new Vector3(direction.Y, 0, -direction.X) * 0.015f;
            Face(basePoint - half, basePoint + half, tip, leaf * (0.68f + (Next() * 0.58f)));
        }
    }

    public void Bank(PathCurves.Piece piece)
    {
        if (!_seen.Add((piece.X, piece.Y)))
        {
            return;
        }

        var tile = new MapPosition(piece.X, piece.Y, level);
        Region(tile);
        var j = piece.Points.Count / 2;
        var centre = new Vector2(piece.Points[j].X, piece.Points[j].Y);
        var along = new Vector2(piece.Tangents[j].X, piece.Tangents[j].Y);
        var side = new Vector2(-along.Y, along.X) * (Next() < 0.5f ? -1 : 1);
        if (bed.ExposedRock(tile.X, tile.Y, roads, out var rock))
        {
            Stone(rock.Point, 0.086f, 0.11f);
        }

        if (roads.Visible && map.GetRoad(tile) != RoadType.None)
        {
            return;
        }

        // A broken inner lip of shale on frozen streams, smaller shingle in the meadows.
        // Stagger the clusters to leave stretches of uninterrupted snow and grass.
        var icy = map.GetRiver(tile) == RiverType.Icy;
        if (_wet && RiverBed.Seed(tile.X, tile.Y) % 23 == 1 && Math.Abs(bed.Reach(piece).Descent(map)) < .12f)
        {
            Driftwood(centre, along, side);
        }

        if ((icy || _wet) && Next() < (icy ? 0.79f : 0.48f))
        {
            var bank = centre - (side * (icy ? 0.255f : 0.266f));
            for (var i = 0; i < 7; i++)
            {
                var p = bank + (along * (i - 3) * 0.087f) + (side * (Next() - 0.5f) * 0.09f);
                var r = (icy ? 0.077f : 0.047f) * (0.54f + Next());
                Stone(p, r, r * (icy ? 1.22f : 0.68f));
            }
        }

        if (Next() < 0.18f)
        {
            return;
        }

        var at = centre + (side * (0.32f + (Next() * 0.09f)));
        var size = 0.061f + (0.071f * Next());
        for (var i = 0; i < 6; i++)
        {
            var p = at + (along * (Next() - 0.5f) * 0.34f) + (side * (Next() - 0.5f) * 0.13f);
            Stone(p, size, size * 0.64f);
            size *= 0.78f;
        }

        if (_wet && Next() < 0.76f)
        {
            if (Next() < 0.32f)
            {
                Roots(at, along, side);
            }
            else
            {
                Reeds(at);
            }
        }
    }

    public void Basin(int x, int y)
    {
        var tile = new MapPosition(x, y, level);
        var links = PathLinks.Rivers(map, tile);
        if ((links & (links - 1)) != 0 || map.GetRoad(tile) != RoadType.None)
        {
            return;
        }

        Region(tile);
        var centre = new Vector2(x, y);
        var outward = Vector2.Left;
        if (links != 0)
        {
            var (dx, dy) = PathLinks.Directions[System.Numerics.BitOperations.TrailingZeroCount((uint)links)];
            outward = -new Vector2(dx, dy).Normalized();
        }

        // Open pools at the downstream end, a high broken rock face around the spring.
        var spring = bed.Spring(map, tile);
        if (!bed.Upstream(tile) && RiverReach.Mouth(map, tile, roads.Visible) is { } mouth)
        {
            var run = new Vector2(mouth.Foot.X - x, mouth.Foot.Y - y).Normalized();
            var side = new Vector2(-run.Y, run.X);
            if (map.GetRiver(tile) == RiverType.Icy && mouth.Falling)
            {
                IceCurtain(centre, run, side, mouth.Drop);
            }

            for (var i = -1; i <= 1; i += 2)
            {
                var bank = centre + (side * i * (.29f + (.095f * Next())));
                Stone(bank + (run * .16f), .108f, .078f + (.091f * Next()));
                Stone(bank + (run * .29f), .131f, .08f + (.12f * Next()));
                Stone(bank - (run * .06f), .073f, .079f);
            }

            if (mouth.Falling)
            {
                var landing = new Vector2(mouth.Foot.X, mouth.Foot.Y);
                var fragment = landing + (side * (Next() < .5f ? .34f : -.34f));
                Stone(fragment - (.146f * run), .176f, .241f);
                Stone(fragment + (.096f * run), .113f, .174f);
            }

            return;
        }
        for (var i = 0; i < (spring ? 10 : 6); i++)
        {
            var angle = (Next() - 0.5f) * 2.95f;
            var at = centre + (outward.Rotated(angle) * (0.31f + (Next() * 0.1f)));
            var r = (spring ? 0.095f : 0.039f) * (0.72f + Next());
            Stone(at, r, r * (spring ? 1.65f : 0.72f));
        }

        if (_wet)
        {
            Reeds(centre + (outward.Rotated(1.48f) * 0.38f));
        }
    }

    private Vector3 Ground(Vector2 point)
    {
        var p = point * MapSpace.TileSize;
        var height = MapSpace.GroundY(map, level, p.X, p.Y) - (Math.Max(roads.Cut(point), Math.Min(0.083f, bed.Cut(point))) * MapSpace.TileSize);
        return new Vector3(p.X, height, p.Y);
    }

    private void Stone(Vector2 point, float radius, float height)
    {
        var c = Ground(point);
        var colour = _stone * (0.73f + (Next() * 0.53f));
        var peak = c + new Vector3(radius * (Next() - 0.5f), height, 0);
        var turn = Next() * Mathf.Tau;
        var first = Vector3.Zero;
        var last = Vector3.Zero;
        for (var i = 0; i <= 6; i++)
        {
            var angle = turn + (i * Mathf.Tau / 6);
            var rim = i == 6 ? first : c + new Vector3(Mathf.Cos(angle) * radius * (0.72f + (Next() * 0.6f)),
                height * (0.24f + (Next() * 0.52f)), Mathf.Sin(angle) * radius * 0.83f);
            if (i == 0)
            {
                first = rim;
            }
            else
            {
                Face(peak, last, rim, colour);
                var down = Vector3.Down * (height + radius);
                Face(last, last + down, rim, colour * 0.75f);
                Face(rim, last + down, rim + down, colour * 0.75f);
            }

            last = rim;
        }
    }

    private void Reeds(Vector2 at)
    {
        for (var i = 0; i < 13; i++)
        {
            var dir = Vector2.Right.Rotated(Next() * Mathf.Tau);
            var foot = Ground(at + (dir * Next() * 0.084f)) - (Vector3.Up * 0.025f);
            var tip = foot + new Vector3(dir.X * 0.07f, 0.15f + (Next() * 0.184f), dir.Y * 0.07f);
            var half = new Vector3(-dir.Y, 0, dir.X) * 0.019f;
            Face(foot - half, foot + half, tip, new Color("a6a354") * (0.6f + (Next() * 0.64f)));
        }
    }

    private void Roots(Vector2 at, Vector2 along, Vector2 side)
    {
        var basePoint = Ground(at + (side * 0.1f));
        for (var i = -1; i <= 1; i++)
        {
            var end = Ground(at - (side * 0.12f) + (along * i * 0.115f));
            var knee = basePoint.Lerp(end, 0.54f) + (Vector3.Up * (0.093f + (Next() * 0.055f)));
            var half = new Vector3(along.X, 0, along.Y) * 0.034f;
            var bark = new Color("68422b");
            Face(basePoint - half, basePoint + half, knee, bark);
            Face(basePoint + half, knee + half, knee, bark.Lightened(0.13f));
            Face(knee, knee + half, end, bark);
            Face(knee, end, end - half, bark.Darkened(0.23f));
        }
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Color colour)
    {
        var normal = (c - a).Cross(b - a).Normalized();
        _points.AddRange([a, b, c]);
        _normals.AddRange([normal, normal, normal]);
        _colours.AddRange([colour, colour, colour]);
    }

    public void Append(ArrayMesh mesh, Material material)
    {
        if (_points.Count == 0)
        {
            return;
        }

        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, material);
    }
}
