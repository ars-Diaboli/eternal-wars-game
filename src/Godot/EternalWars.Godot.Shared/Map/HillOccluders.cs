using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Use the exact steep ground already drawn for the sun, restricted to explored tiles.</summary>
internal sealed class HillOccluders(MapViewContext context, int level, MeshInstance3D[,] chunks)
{
    private readonly Dictionary<MeshInstance3D, MapOccluder> _hills = [];
    private readonly HashSet<MeshInstance3D> _changed = [];
    private readonly List<Vector3> _vertices = [];
    private readonly List<int> _faces = [];
    private int[] _remap = [];
    private sealed record Slope(Vector3[] Points, Dictionary<MapPosition, List<int>> Faces);
    private readonly Dictionary<MeshInstance3D, Slope> _slopes = [];

    public void Follow(AdventureMapView owner)
    {
        void Rebuild()
        {
            _changed.Clear();
            foreach (var piece in _slopes.Keys) Refresh(piece);
        }

        var flush = Callable.From(() =>
        {
            foreach (var piece in _changed) Refresh(piece);
            _changed.Clear();
        });
        owner.WhileInTree(() => context.ViewerChanged += Rebuild, () => context.ViewerChanged -= Rebuild);
        owner.SubscribeWhileInTree<TilesRevealed>(context.Events, e =>
        {
            if (context.Viewer != e.Player) return;
            var pending = _changed.Count > 0;
            foreach (var tile in e.Positions)
            {
                if (tile.Level != level) continue;
                var piece = chunks[tile.X / context.GroundChunkTiles, tile.Y / context.GroundChunkTiles];
                if (_slopes.TryGetValue(piece, out var slope) && slope.Faces.ContainsKey(tile)) _changed.Add(piece);
            }

            if (!pending && _changed.Count > 0) flush.CallDeferred();
        });
    }

    // Index the same pooled geometry before the ground upload returns its arrays.
    // A reveal of flat land must never read a mesh back or rebuild a hill.
    public void Replace(MeshInstance3D piece, ReadOnlySpan<Vector3> points, ReadOnlySpan<int> indices)
    {
        _changed.Remove(piece);
        _slopes.Remove(piece);
        Remove(piece);
        var low = float.PositiveInfinity;
        var high = float.NegativeInfinity;
        foreach (var p in points)
        {
            low = Math.Min(low, p.Y);
            high = Math.Max(high, p.Y);
        }
        if (high - low < 0.6f) return;

        var tiles = new Dictionary<MapPosition, List<int>>();
        for (var i = 0; i < indices.Length; i += 3)
        {
            var a = points[indices[i]];
            var b = points[indices[i + 1]];
            var c = points[indices[i + 2]];
            var tile = MapSpace.ToMap((a + b + c) / 3, level);
            if (!context.State.Map.Contains(tile)) continue;

            // Skip the loose ledges extending across a tile or chunk boundary.
            var half = MapSpace.TileSize * 0.5001f;
            bool Inside(Vector3 p) => Math.Abs(p.X - tile.X * MapSpace.TileSize) <= half
                && Math.Abs(p.Z - tile.Y * MapSpace.TileSize) <= half;
            if (!Inside(a) || !Inside(b) || !Inside(c)) continue;
            if (!tiles.TryGetValue(tile, out var local)) tiles[tile] = local = [];
            local.AddRange(indices.Slice(i, 3));
        }

        if (tiles.Count == 0) return;
        _slopes.Add(piece, new Slope(points.ToArray(), tiles));
        Refresh(piece);
    }

    private void Refresh(MeshInstance3D piece)
    {
        var slope = _slopes[piece];
        var vertices = _vertices;
        var faces = _faces;
        vertices.Clear();
        faces.Clear();
        if (_remap.Length < slope.Points.Length) _remap = new int[slope.Points.Length];
        else Array.Clear(_remap, 0, slope.Points.Length);
        var remap = _remap;
        foreach (var (tile, indices) in slope.Faces)
        {
            if (!context.Viewer.HasValue || !context.IsExplored(tile)) continue;
            foreach (var index in indices)
            {
                if (remap[index] == 0)
                {
                    vertices.Add(slope.Points[index]);
                    remap[index] = vertices.Count;
                }
                faces.Add(remap[index] - 1);
            }
        }

        if (faces.Count == 0)
        {
            Remove(piece);
            return;
        }
        if (_hills.TryGetValue(piece, out var existing))
        {
            ((ArrayOccluder3D)existing.Occluder).SetArrays(CollectionsMarshal.AsSpan(vertices), CollectionsMarshal.AsSpan(faces));
        }
        else
        {
            var shape = new ArrayOccluder3D();
            shape.SetArrays(CollectionsMarshal.AsSpan(vertices), CollectionsMarshal.AsSpan(faces));
            var hill = new MapOccluder { Name = "HillOccluder" };
            hill.Bind(piece, shape, Transform3D.Identity);
            _hills.Add(piece, hill);
        }
    }

    private void Remove(MeshInstance3D piece)
    {
        if (!_hills.Remove(piece, out var hill)) return;
        hill.Retire();
    }

    public void Release()
    {
        foreach (var piece in _slopes.Keys) Remove(piece);
        _changed.Clear();
        _slopes.Clear();
    }
}
