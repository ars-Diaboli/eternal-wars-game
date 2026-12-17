using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Shared samples for the drawn terrain, fords and shoreline. Distances are in tiles (ADR-598).</summary>
internal sealed class RiverBed
{
    private readonly PathDistances _samples = new();
    private readonly Dictionary<(int, int), Vector2> _rocks = [];

    private readonly HashSet<(int, int)> _starts = [];

    public PathCurves.Layout Layout { get; private set; } = new([], []);

    public bool Visible { get; set; } = true;

    public void Lay(AdventureMap map, int level)
    {
        Layout = PathCurves.Rivers(map, level);
        _samples.Clear();
        _rocks.Clear();
        _starts.Clear();
        foreach (var piece in Layout.Pieces)
        {
            foreach (var p in piece.Points)
            {
                _samples.Stamp(new Vector2(p.X, p.Y), 0);
            }

            var key = (piece.X, piece.Y);
            if (piece.StartLength == 0)
            {
                _starts.Add(key);
            }

            if (Seed(piece.X, piece.Y) % 5 == 0)
            {
                var j = piece.Points.Count / 2;
                var point = piece.Points[j];
                var tangent = piece.Tangents[j];
                _rocks.TryAdd(key, new Vector2(point.X, point.Y) + (new Vector2(-tangent.Y, tangent.X) * 0.105f));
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

    public bool Rock(int x, int y, out Vector2 position) => _rocks.TryGetValue((x, y), out position);

    public float Foam(Vector2 at)
    {
        var nearest = 1f;
        for (var y = Mathf.RoundToInt(at.Y) - 1; y <= Mathf.RoundToInt(at.Y) + 1; y++)
        {
            for (var x = Mathf.RoundToInt(at.X) - 1; x <= Mathf.RoundToInt(at.X) + 1; x++)
            {
                if (Rock(x, y, out var rock))
                {
                    nearest = Math.Min(nearest, at.DistanceSquaredTo(rock));
                }
            }
        }

        return 1f - Mathf.SmoothStep(0.003f, 0.078f, nearest);
    }

    public float Distance(Vector2 at) => _samples.Distance(at);

    public float Cut(Vector2 at) => Visible ? 0.15f * (1 - Mathf.SmoothStep(0.19f, 0.505f, Distance(at))) : 0;
}
