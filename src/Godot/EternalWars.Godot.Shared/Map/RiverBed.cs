using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Shared samples for the drawn terrain, fords and shoreline. Distances are in tiles (ADR-598).</summary>
internal sealed class RiverBed
{
    private readonly PathDistances _samples = new();
    private readonly Dictionary<(int, int), (Vector2 Point, Vector2 Flow)> _rocks = [];
    private readonly Dictionary<(int, int), PathCurves.Piece> _course = [];

    private readonly HashSet<(int, int)> _starts = [];

    public PathCurves.Layout Layout { get; private set; } = new([], []);

    public bool Visible { get; set; } = true;

    public void Lay(AdventureMap map, int level)
    {
        Layout = PathCurves.Rivers(map, level);
        _samples.Clear();
        _rocks.Clear();
        _course.Clear();
        _starts.Clear();
        foreach (var piece in Layout.Pieces)
        {
            foreach (var p in piece.Points)
            {
                _samples.Stamp(new Vector2(p.X, p.Y), 0);
            }

            var key = (piece.X, piece.Y);
            _course.TryAdd(key, piece);
            if (piece.StartLength == 0)
            {
                _starts.Add(key);
            }

            if (Seed(piece.X, piece.Y) % 5 == 0)
            {
                var j = piece.Points.Count / 2;
                var point = piece.Points[j];
                var tangent = piece.Tangents[j];
                var rock = new Vector2(point.X, point.Y) + (new Vector2(-tangent.Y, tangent.X) * 0.105f);
                _rocks.TryAdd(key, (rock, new Vector2(tangent.X, tangent.Y)));
            }
        }

        foreach (var (x, y) in Layout.Nodes)
        {
            var links = PathLinks.Rivers(map, new MapPosition(x, y, level));
            if ((links & (links - 1)) == 0)
            {
                // A slightly off-centre basin at springs and mouths, including isolated pools.
                _samples.Stamp(new Vector2(x, y), Spring(x, y) ? 0.068f : 0.126f);
                _samples.Stamp(new Vector2(x + 0.075f, y - 0.06f), 0.047f);
            }
        }
    }

    public static uint Seed(int x, int y) => unchecked(((uint)x * 73856093u) ^ ((uint)y * 19349663u) ^ 73471u);

    public bool Spring(int x, int y) => _starts.Contains((x, y));

    public PathCurves.Piece? Course(int x, int y) => _course.GetValueOrDefault((x, y));

    // A visible ford clears the stone and its whole downstream wake together.
    public bool ExposedRock(int x, int y, RoadBed roads, out (Vector2 Point, Vector2 Flow) rock) =>
        _rocks.TryGetValue((x, y), out rock) && (!roads.Visible || roads.Distance(rock.Point) > 0.31f);

    // Narrow V-shaped trails open downstream of exposed rocks. Store their strength on the
    // strip vertices so the shader can move foam through each wake without a per-pixel search.
    public float Foam(Vector2 at, RoadBed roads, out float wake)
    {
        var nearest = 1f;
        wake = 0;
        for (var y = Mathf.RoundToInt(at.Y) - 1; y <= Mathf.RoundToInt(at.Y) + 1; y++)
        {
            for (var x = Mathf.RoundToInt(at.X) - 1; x <= Mathf.RoundToInt(at.X) + 1; x++)
            {
                if (ExposedRock(x, y, roads, out var rock))
                {
                    var delta = at - rock.Point;
                    nearest = Math.Min(nearest, delta.LengthSquared());
                    var run = delta.Dot(rock.Flow);
                    if (run > 0 && run < 0.64f)
                    {
                        var line = Math.Abs(delta.Cross(rock.Flow)) - (0.044f + (run * 0.23f));
                        var trail = (1 - Mathf.SmoothStep(0.012f, 0.095f, Math.Abs(line))) * (1 - (run / 0.64f));
                        wake = Math.Max(wake, trail);
                    }
                }
            }
        }

        return 1f - Mathf.SmoothStep(0.003f, 0.078f, nearest);
    }

    public float Distance(Vector2 at) => _samples.Distance(at);

    public float Cut(Vector2 at) => Visible ? 0.15f * (1 - Mathf.SmoothStep(0.19f, 0.505f, Distance(at))) : 0;
}
