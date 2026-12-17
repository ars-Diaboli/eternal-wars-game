using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Sparse tile buckets for road and river terrain cuts, also sampled across chunk seams.</summary>
internal sealed class PathDistances
{
    private readonly Dictionary<(int, int), List<(Vector2 Point, float Extra)>> _samples = [];

    public void Clear() => _samples.Clear();

    public void Stamp(Vector2 point, float extra)
    {
        for (var y = Mathf.FloorToInt(point.Y - 0.68f); y <= Mathf.FloorToInt(point.Y + 0.68f); y++)
        {
            for (var x = Mathf.FloorToInt(point.X - 0.68f); x <= Mathf.FloorToInt(point.X + 0.68f); x++)
            {
                if (!_samples.TryGetValue((x, y), out var list))
                {
                    _samples[(x, y)] = list = [];
                }

                list.Add((point, extra));
            }
        }
    }

    public float Distance(Vector2 at)
    {
        if (!_samples.TryGetValue((Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Y)), out var samples))
        {
            return 1;
        }

        var nearest = 1f;
        foreach (var (point, extra) in samples)
        {
            nearest = Math.Min(nearest, at.DistanceTo(point) - extra);
        }

        return nearest;
    }
}
