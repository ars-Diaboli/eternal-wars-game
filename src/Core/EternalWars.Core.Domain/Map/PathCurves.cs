using System.Numerics;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>
/// Roads and rivers as smooth centre lines (ADR-482, ADR-598), for drawing only. The rules read the tiles. Each link between two tiles
/// (<see cref="PathLinks"/>) is a piece of a uniform cubic B-spline whose control points are the tiles' centres, so a road turns in a curve
/// inside its corner tile instead of meeting itself at the centre. A tile that is a node (an end, a fork, a lone tile: not two links) keeps
/// its centre and its curves end there, each straight toward its neighbour; a straight stretch twists a little, each tile's control point
/// pushed sideways by a fixed amount drawn from its place (<see cref="Twist"/>), so a long road wavers as a hand-drawn one does. The curves
/// run in chains from node to node (or round a loop) and carry their length from the chain's start, so a picture laid along them runs on
/// unbroken. Every curve is cut at its middle into two halves, each its own tile's, so a tile's kind and its drawing square own its half.
/// </summary>
public static class PathCurves
{
    /// <summary>How far, in tiles, a straight stretch's control point may be pushed sideways.</summary>
    public const float Twist = 0.12f;

    /// <summary>The final lateral bend shared by the road surface, roadbed and bridge deck.</summary>
    public static Vector2 BendRoad(Vector2 point)
    {
        var phase = (point.X * 1.24f) + (point.Y * 0.74f);
        return point + new Vector2(0.13f * MathF.Sin(phase + 2.4f), 0.16f * MathF.Sin(phase));
    }

    /// <summary>Samples along a curve a tile long; a diagonal one has more. Even, so the middle is a sample.</summary>
    private const int SamplesPerTile = 8;

    /// <summary>
    /// Half a curve, from (<see cref="X"/>, <see cref="Y"/>)'s side of a link: <see cref="Points"/> in tiles (a tile's centre at its whole
    /// coordinates), the curve's unit <see cref="Tangents"/> there (exact, so two halves meet edge to edge), <see cref="StartLength"/> the
    /// chain's length at the first point.
    /// </summary>
    public sealed record Piece(int X, int Y, IReadOnlyList<Vector2> Points, IReadOnlyList<Vector2> Tangents, float StartLength);

    /// <summary>The level's half curves, and its nodes (ends, forks and lone tiles, where a joint covers the meeting).</summary>
    public sealed record Layout(IReadOnlyList<Piece> Pieces, IReadOnlyList<(int X, int Y)> Nodes);

    /// <summary>One continuous layout across changes of water type. The renderer chooses the material per half link.</summary>
    public static Layout Rivers(AdventureMap map, int level) =>
        Of((x, y) => map.Contains(new MapPosition(x, y, level)) && map.GetRiver(new MapPosition(x, y, level)) != RiverType.None,
            map.Width, map.Height, level, river: true);

    /// <summary>The roads of <paramref name="level"/> of <paramref name="map"/>.</summary>
    public static Layout Roads(AdventureMap map, int level) =>
        Of((x, y) => map.Contains(new MapPosition(x, y, level)) && map.GetRoad(new MapPosition(x, y, level)) != RoadType.None, map.Width, map.Height,
            level);

    /// <summary>
    /// The curves of a <paramref name="width"/> × <paramref name="height"/> level where <paramref name="has"/> tells which tiles have a path;
    /// <paramref name="salt"/> varies the twist (the level).
    /// </summary>
    public static Layout Of(Func<int, int, bool> has, int width, int height, int salt = 0, bool river = false)
    {
        var links = new int[width, height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                links[x, y] = PathLinks.Of(has, x, y);
            }
        }

        var builder = new Builder(links, has, salt, river);
        return builder.Build();
    }

    /// <summary>The point at <paramref name="t"/> (0 to 1) of the B-spline span between <paramref name="a"/> and <paramref name="b"/>.</summary>
    internal static Vector2 Spline(Vector2 before, Vector2 a, Vector2 b, Vector2 after, float t)
    {
        var (t2, t3) = (t * t, t * t * t);
        return ((before * (1 - t) * (1 - t) * (1 - t)) + (a * ((3 * t3) - (6 * t2) + 4)) + (b * ((-3 * t3) + (3 * t2) + (3 * t) + 1)) + (after * t3)) / 6;
    }

    /// <summary>The direction of the span at <paramref name="t"/> (its derivative), not normalised.</summary>
    internal static Vector2 SplineDirection(Vector2 before, Vector2 a, Vector2 b, Vector2 after, float t)
    {
        var t2 = t * t;
        return ((before * (-3 * (1 - t) * (1 - t))) + (a * ((9 * t2) - (12 * t))) + (b * ((-9 * t2) + (6 * t) + 3)) + (after * (3 * t2))) / 6;
    }

    private sealed class Builder(int[,] links, Func<int, int, bool> has, int salt, bool river)
    {
        private readonly HashSet<(int, int, int, int)> _done = [];
        private readonly List<Piece> _pieces = [];

        private int Width => links.GetLength(0);

        private int Height => links.GetLength(1);

        public Layout Build()
        {
            var nodes = new List<(int X, int Y)>();
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (has(x, y) && Degree(x, y) != 2)
                    {
                        nodes.Add((x, y));
                    }
                }
            }

            // The chains from each node, then whatever is left: loops with no node on them.
            foreach (var (x, y) in nodes)
            {
                foreach (var direction in Directions(x, y))
                {
                    Walk(x, y, direction);
                }
            }

            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (Degree(x, y) == 2)
                    {
                        Walk(x, y, Directions(x, y).First());
                    }
                }
            }

            return new Layout(_pieces, nodes);
        }

        private int Degree(int x, int y) => BitOperations.PopCount((uint)links[x, y]);

        private IEnumerable<int> Directions(int x, int y) => Enumerable.Range(0, 8).Where(i => (links[x, y] & (1 << i)) != 0);

        /// <summary>Follows the chain out of (x, y) toward <paramref name="direction"/> until a node, or its own start round a loop.</summary>
        private void Walk(int x, int y, int direction)
        {
            var length = 0f;
            while (true)
            {
                var (dx, dy) = PathLinks.Directions[direction];
                var (nx, ny) = (x + dx, y + dy);
                if (!_done.Add(Key(x, y, nx, ny)))
                {
                    return;
                }

                length = Curve(x, y, nx, ny, length);
                if (Degree(nx, ny) != 2)
                {
                    return;
                }

                var back = (direction + 4) % 8;
                direction = Directions(nx, ny).First(i => i != back);
                (x, y) = (nx, ny);
            }
        }

        private static (int, int, int, int) Key(int x, int y, int nx, int ny) =>
            (x, y).CompareTo((nx, ny)) < 0 ? (x, y, nx, ny) : (nx, ny, x, y);

        /// <summary>The curve from (x, y) to (nx, ny), cut into its two halves; the chain's length at its end.</summary>
        private float Curve(int x, int y, int nx, int ny, float length)
        {
            var (a, b) = (Point(x, y), Point(nx, ny));
            var (before, after) = (Beyond(x, y, nx, ny), Beyond(nx, ny, x, y));
            var samples = SamplesPerTile * Math.Max(1, (int)MathF.Round(Vector2.Distance(a, b)));
            var points = new Vector2[samples + 1];
            var tangents = new Vector2[samples + 1];
            for (var i = 0; i <= samples; i++)
            {
                points[i] = Spline(before, a, b, after, (float)i / samples);
                tangents[i] = Vector2.Normalize(SplineDirection(before, a, b, after, (float)i / samples));
            }

            var middle = samples / 2;
            var half = Length(points, 0, middle);
            _pieces.Add(new Piece(x, y, points[..(middle + 1)], tangents[..(middle + 1)], length));
            _pieces.Add(new Piece(nx, ny, points[middle..], tangents[middle..], length + half));
            return length + half + Length(points, middle, samples);
        }

        private static float Length(Vector2[] points, int from, int to)
        {
            var sum = 0f;
            for (var i = from; i < to; i++)
            {
                sum += Vector2.Distance(points[i], points[i + 1]);
            }

            return sum;
        }

        /// <summary>
        /// The control point past (x, y) seen from (fromX, fromY): the next tile's on a stretch, or the mirror of (fromX, fromY)'s at a node, so
        /// the curve ends on the node's centre heading straight for its neighbour.
        /// </summary>
        private Vector2 Beyond(int x, int y, int fromX, int fromY)
        {
            if (Degree(x, y) != 2)
            {
                return (2 * Point(x, y)) - Point(fromX, fromY);
            }

            var back = Enumerable.Range(0, 8).First(i => PathLinks.Directions[i] == (fromX - x, fromY - y));
            var (dx, dy) = PathLinks.Directions[Directions(x, y).First(i => i != back)];
            return Point(x + dx, y + dy);
        }

        /// <summary>
        /// A tile's control point: its centre, pushed sideways on a straight stretch whose neighbours run straight on too (a bend's curve keeps
        /// its round shape).
        /// </summary>
        private Vector2 Point(int x, int y)
        {
            var centre = new Vector2(x, y);
            if (river)
            {
                return RiverPoint(x, y, centre);
            }

            if (!PathLinks.IsStraight(links[x, y]))
            {
                return centre;
            }

            var directions = Directions(x, y).ToList();
            foreach (var i in directions)
            {
                var (dx, dy) = PathLinks.Directions[i];
                if (!PathLinks.IsStraight(links[x + dx, y + dy]))
                {
                    return centre;
                }
            }

            var (ax, ay) = PathLinks.Directions[directions[0]];
            var across = Vector2.Normalize(new Vector2(-ay, ax));
            return centre + (across * Twist * Noise(x, y));
        }

        // A river is wider than a road. Round off staircase controls before fitting the spline so
        // the inside bank doesn't fold at every elbow. Keep junctions fixed and bends within the tile.
        private Vector2 RiverPoint(int x, int y, Vector2 centre)
        {
            if (Degree(x, y) != 2)
            {
                return centre;
            }

            var directions = Directions(x, y).ToArray();
            var (ax, ay) = PathLinks.Directions[directions[0]];
            var (bx, by) = PathLinks.Directions[directions[1]];
            if (!PathLinks.IsStraight(links[x, y]))
            {
                return centre + (new Vector2(ax + bx, ay + by) * 0.245f);
            }

            if (!PathLinks.IsStraight(links[x + ax, y + ay]) || !PathLinks.IsStraight(links[x + bx, y + by]))
            {
                return centre;
            }

            // Correlated offsets give long sweeps even on ruler-straight channels.
            var phase = (x * 0.79f) + (y * 1.07f) + (salt * 2.4f);
            var drift = (0.32f * MathF.Sin(phase)) + (0.09f * MathF.Sin((x * 1.23f) - (y * 0.55f)));
            return centre + (Vector2.Normalize(new Vector2(-ay, ax)) * drift);
        }

        /// <summary>A fixed number from −1 to 1 for the tile (splitmix64 of its place and the salt).</summary>
        private float Noise(int x, int y)
        {
            var z = (ulong)(uint)x | ((ulong)(uint)y << 32);
            z += 0x9E3779B97F4A7C15UL * (ulong)(uint)(salt + 1);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return ((z >> 40) / (float)(1UL << 24) * 2) - 1;
        }
    }
}
