using EternalWars.Core.Domain.Common;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class GroundClutterView
{
    // Keep sparse anchors in their original chunks. Losing sight can retire a flight
    // immediately without rebuilding any grass or querying the live object index.
    private readonly Dictionary<MultiMeshInstance3D, float[]> _flights = [];
    private float[] _visibleFlights = [];
    private readonly HashSet<MultiMeshInstance3D> _changedFlights = [];

    private void RefreshFlights(IReadOnlyList<MapPosition> entered, IReadOnlyList<MapPosition> left)
    {
        if (_models is null || _flights.Count == 0) return;
        Collect(entered);
        Collect(left);
        foreach (var node in _changedFlights) ShowFlights(node, _flights[node]);
        _changedFlights.Clear();

        void Collect(IReadOnlyList<MapPosition> tiles)
        {
            foreach (var tile in tiles)
            {
                if (tile.Level == _level && _chunks[tile.X / ChunkTiles, tile.Y / ChunkTiles, _models.Flight] is { } node)
                {
                    _changedFlights.Add(node);
                }
            }
        }
    }

    private void RefreshFlights()
    {
        foreach (var (node, anchors) in _flights)
        {
            ShowFlights(node, anchors);
        }
    }

    private void ShowFlights(MultiMeshInstance3D node, float[] anchors)
    {
        if (!_context.AtmosphereEnabled || _context.LowGround || _context.Viewer is null || anchors.Length == 0)
        {
            node.Visible = false;
            return;
        }

        if (_visibleFlights.Length < anchors.Length) _visibleFlights = new float[anchors.Length];
        var used = 0;
        for (var i = 0; i < anchors.Length; i += Stride)
        {
            var tile = new MapPosition(Mathf.RoundToInt(anchors[i + 3] / MapSpace.TileSize),
                Mathf.RoundToInt(anchors[i + 11] / MapSpace.TileSize), _level);
            if (!_context.IsInSight(tile)) continue;
            anchors.AsSpan(i, Stride).CopyTo(_visibleFlights.AsSpan(used));
            used += Stride;
        }

        node.Visible = used > 0;
        node.Multimesh.VisibleInstanceCount = used / Stride;
        if (used > 0)
        {
            // Keep the entire GPU buffer inside this chunk, including the hidden tail.
            for (var i = used; i < anchors.Length; i += Stride)
            {
                _visibleFlights.AsSpan(0, Stride).CopyTo(_visibleFlights.AsSpan(i));
            }
            RenderingServer.MultimeshSetBuffer(node.Multimesh.GetRid(), _visibleFlights.AsSpan(0, anchors.Length));
        }
    }
}
