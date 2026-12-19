using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed class OpeningObjectIndex
{
    private const int BucketShift = 3;
    internal const ulong BindSliceBudgetUsec = 6000;
    private readonly Dictionary<(int X, int Y), HashSet<MapObjectId>> _buckets = [];
    private readonly Viewport _viewport;
    private readonly Func<MapObjectId, KnownObject?> _find;
    private readonly Func<MapObjectId, bool> _isDrawn;
    private readonly Action<KnownObject> _add;
    private readonly Queue<MapObjectId> _visible = new();

    internal OpeningObjectIndex(Viewport viewport, AdventureMap map, IEnumerable<KnownObject> knownObjects,
        Func<MapObjectId, KnownObject?> find, Func<MapObjectId, bool> isDrawn, Action<KnownObject> add)
    {
        (_viewport, _find, _isDrawn, _add) = (viewport, find, isDrawn, add);
        foreach (var known in knownObjects)
        {
            var left = Bucket(known.Position.X);
            var top = Bucket(known.Position.Y);
            var right = Bucket(known.Position.X + known.Footprint.Width - 1);
            var bottom = Bucket(known.Position.Y + known.Footprint.Height - 1);
            for (var y = top; y <= bottom; y++)
            {
                for (var x = left; x <= right; x++)
                {
                    if (!_buckets.TryGetValue((x, y), out var ids))
                    {
                        _buckets[(x, y)] = ids = [];
                    }

                    ids.Add(known.Id);
                }
            }
        }

        _map = map;
    }

    private readonly AdventureMap _map;

    internal void Prioritize(CornerArea area)
    {
        _visible.Clear();
        if (area.IsEmpty)
        {
            return;
        }

        var left = Math.Max(0, Bucket(area.Left));
        var top = Math.Max(0, Bucket(area.Top));
        var right = Bucket(Math.Min(_map.Width - 1, area.Right - 1));
        var bottom = Bucket(Math.Min(_map.Height - 1, area.Bottom - 1));
        var ids = new HashSet<MapObjectId>();
        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                if (_buckets.TryGetValue((x, y), out var found))
                {
                    ids.UnionWith(found);
                }
            }
        }

        var camera = _viewport.GetCamera3D();
        var cameraPosition = camera.GlobalPosition;
        var planes = camera.GetFrustum().ToArray();
        var prioritized = new List<(MapObjectId Id, float Distance)>();
        foreach (var id in ids)
        {
            if (!_isDrawn(id) && _find(id) is { } current && OpeningView.NearView(planes, current))
            {
                var middle = MapSpace.ToWorld(current.Position) + new Vector3(
                    (current.Footprint.Width - 1) * MapSpace.TileSize * 0.5f, 0,
                    (current.Footprint.Height - 1) * MapSpace.TileSize * 0.5f);
                var x = middle.X - cameraPosition.X;
                var z = middle.Z - cameraPosition.Z;
                prioritized.Add((id, (x * x) + (z * z)));
            }
        }

        prioritized.Sort(static (left, right) => left.Distance.CompareTo(right.Distance));
        foreach (var (id, _) in prioritized)
        {
            _visible.Enqueue(id);
        }
    }

    internal bool DrawUntil(ulong deadline)
    {
        while (_visible.TryDequeue(out var id))
        {
            if (!_isDrawn(id) && _find(id) is { } current)
            {
                _add(current);
            }
            if (Time.GetTicksUsec() >= deadline) break;
        }
        return _visible.Count != 0;
    }

    internal IEnumerable<int> DrawPriorityInSlices(int level)
    {
        while (DrawUntil(Time.GetTicksUsec() + BindSliceBudgetUsec))
        {
            yield return level;
        }
    }

    internal static IEnumerable<int> DrawInitialInSlices(IReadOnlyList<KnownObject> initial, int count,
        Func<MapObjectId, KnownObject?> find, Func<MapObjectId, bool> isDrawn, Action<KnownObject> add)
    {
        var sliceStarted = Time.GetTicksUsec();
        for (var i = 0; i < initial.Count; i++)
        {
            if (!isDrawn(initial[i].Id) && find(initial[i].Id) is { } known)
            {
                add(known);
            }

            if ((i + 1) % count == 0 || Time.GetTicksUsec() - sliceStarted >= BindSliceBudgetUsec)
            {
                yield return i;
                sliceStarted = Time.GetTicksUsec();
            }
        }
    }

    private static int Bucket(int tile) => tile >> BucketShift;
}