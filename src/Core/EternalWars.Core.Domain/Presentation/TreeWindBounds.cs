using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Conservative bounds of a tree throughout a gust and a rider's passage (ADR-715).</summary>
public sealed class TreeWindBounds
{
    // Fit each occupied part of the crown separately. Rotating one box would include
    // empty corners, and applying the tip's motion to the trunk would overstate its reach.
    private const int Side = 4;
    private readonly Cell[] _cells = new Cell[Side * Side * Side];
    private readonly Vector3 _minimum;
    private readonly Vector3 _toCell;
    private readonly Vector3 _motion;

    private struct Cell
    {
        public Vector3 Low;
        public Vector3 High;
        public float Sway;
        public bool Used;
    }

    public TreeWindBounds(Vector3 minimum, Vector3 size, float gust, float rider)
    {
        _minimum = minimum;
        _toCell = new Vector3(Side) / Vector3.Max(size, new Vector3(0.001f));

        // meadow_wind.gdshaderinc: brush_past has magnitude <= r * (1 - smoothstep(.18,1.18,r²)).
        // In the fade, t = r² - .18. The maximum solves 14t² + 1.16t - 1 = 0 and is < .555.
        // BREEZE and the rider impulse act in world space, along either sign of each axis.
        var brush = 0.56f * rider * 1.8f;
        _motion = new((0.912f * gust) + brush, 0, (0.410f * gust) + brush);
    }

    /// <summary>Include all source vertices once, across wood and leaves and every index LOD.</summary>
    public void Include(Vector3 vertex, float baseY, float height, float sway)
    {
        var p = (vertex - _minimum) * _toCell;
        ref var cell = ref _cells[((Index(p.X) * Side + Index(p.Y)) * Side) + Index(p.Z)];
        cell.Low = cell.Used ? Vector3.Min(cell.Low, vertex) : vertex;
        cell.High = cell.Used ? Vector3.Max(cell.High, vertex) : vertex;
        cell.Used = true;
        var h = Math.Clamp((vertex.Y - baseY) / Math.Max(height, 0.001f), 0, 1);
        cell.Sway = Math.Max(cell.Sway, Math.Abs(sway * height) * h * h);
    }

    private static int Index(float value) => Math.Clamp((int)value, 0, Side - 1);

    /// <summary>Fit one instance using its basis columns, relative to its origin.</summary>
    public (Vector3 Low, Vector3 High) Fit(Vector3 x, Vector3 y, Vector3 z)
    {
        var low = new Vector3(float.PositiveInfinity);
        var high = new Vector3(float.NegativeInfinity);
        var motion = _motion * Math.Max(y.Length(), 0.0001f);
        var ax = Vector3.Abs(x);
        var ay = Vector3.Abs(y);
        var az = Vector3.Abs(z);
        foreach (ref readonly var cell in _cells.AsSpan())
        {
            if (!cell.Used) continue;
            var centre = (cell.Low + cell.High) * 0.5f;
            var extent = (cell.High - cell.Low) * 0.5f;
            var at = (x * centre.X) + (y * centre.Y) + (z * centre.Z);
            var half = (ax * extent.X) + (ay * extent.Y) + (az * extent.Z) + (motion * cell.Sway);
            low = Vector3.Min(low, at - half);
            high = Vector3.Max(high, at + half);
        }

        return (low, high);
    }
}
