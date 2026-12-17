using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The ground clutter of one level (RMG-20, ADR-425): the pieces <see cref="GroundClutter"/> puts on each open tile, standing on the ground
/// where the terrain view draws it. A look only: it never blocks, and the fog's pass hides it on hidden tiles like the ground. Tiles an
/// object the viewer knows stands on (all objects without a viewer) stay bare.
/// </summary>
/// <remarks>
/// The pieces are instances of one <see cref="MultiMesh"/> per model and square of <see cref="ChunkTiles"/> tiles, so a 192 map's tens of
/// thousands of pieces are a few draw calls near the camera: a square past <see cref="RangeEnd"/> is not drawn, and none casts a shadow.
/// A change of terrain, roads, rivers, heights or objects marks the squares it reaches (a new viewer, those where it knows a tile taken or
/// free otherwise), which are built again once in the next frame. While
/// <see cref="MapViewContext.GroundClutter"/> is off or the editor hides the terrain, nothing is built; while the level is not shown, the marked
/// squares wait until it is.
/// </remarks>
public partial class GroundClutterView : Node3D
{
    /// <summary>The side of a square of clutter, in tiles.</summary>
    public const int ChunkTiles = 16;

    /// <summary>How far from the camera a square's clutter is drawn (world units; the camera is 6 to 40 from what it looks at).</summary>
    public const float RangeEnd = 34f;

    private const int Stride = 16; // a Transform3D's 12 floats, row by row with the origin last in each, then the colour's 4

    private ClutterModels? _models;

    private readonly Dictionary<MapPosition, int> _occupied = [];
    private readonly Dictionary<MapObjectId, List<MapPosition>> _tilesOf = [];
    private readonly HashSet<(int X, int Y)> _dirty = [];

    /// <summary>A square's instances by model while it is built (<see cref="Stride"/> floats each), and how many; reused square after square.</summary>
    private float[][] _buffers = [];
    private int[] _counts = [];
    private MultiMeshInstance3D?[,,] _chunks = new MultiMeshInstance3D?[0, 0, 0];
    private MapViewContext _context = null!;
    private AdventureMap _map = null!;
    private int _level;
    private bool _built;

    /// <summary>How many pieces are drawn on the level (for the editor's timing).</summary>
    public int PieceCount { get; private set; }

    /// <summary>How long building the level's squares has taken in all, in milliseconds (for the editor's timing).</summary>
    public double BuildMs { get; private set; }

    public void Bind(MapViewContext context, int level)
    {
        _context = context;
        _map = context.State.Map;
        _level = level;
        Occupy();
        ShowClutter();

        this.WhileInTree(
            () =>
            {
                context.GroundClutterChanged += ShowClutter;
                context.HiddenChanged += ShowClutter;
                context.ViewerChanged += Reoccupy;
            },
            () =>
            {
                context.GroundClutterChanged -= ShowClutter;
                context.HiddenChanged -= ShowClutter;
                context.ViewerChanged -= Reoccupy;
            });

        var events = context.Events;
        this.SubscribeWhileInTree<KnownObjectsChanged>(events, e =>
        {
            if (e.Player == _context.Viewer)
            {
                e.Objects.ToList().ForEach(Reoccupy);
            }
        });
        this.SubscribeWhileInTree<MapObjectPlaced>(events, e => ReoccupyLive(e.Object));
        this.SubscribeWhileInTree<MapObjectRemoved>(events, e => ReoccupyLive(e.Object));
        this.SubscribeWhileInTree<MapObjectMoved>(events, e => ReoccupyLive(e.Object));
        this.SubscribeWhileInTree<MapObjectChanged>(events, e => ReoccupyLive(e.Object));
        this.SubscribeWhileInTree<TerrainPainted>(events, e =>
        {
            var area = ReliefSurface.ReachOfPaint(e.Positions.Where(p => p.Level == _level));
            if (!area.IsEmpty)
            {
                MarkTiles(area.Left - 1, area.Top - 1, area.Right, area.Bottom);
            }
        });
        this.SubscribeWhileInTree<RoadsPainted>(events, e => Mark(e.Positions));
        this.SubscribeWhileInTree<RiversPainted>(events, e => Mark(e.Positions));
        this.SubscribeWhileInTree<GroundHeightsChanged>(events, e =>
        {
            if (e.Level == _level && !e.Area.IsEmpty)
            {
                var reach = ReliefSurface.Reach(e.Area); // corner (x, y) touches the tiles x - 1 … x, y - 1 … y
                MarkTiles(reach.Left - 1, reach.Top - 1, reach.Right, reach.Bottom);
            }
        });
    }

    /// <summary>The marked squares are built again, once a frame however many changes marked them.</summary>
    public override void _Process(double delta) => BuildMarked();

    /// <summary>Shown again (its level, or the clutter itself): the squares marked meanwhile are built before the frame is drawn.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged)
        {
            BuildMarked();
        }
    }

    private void BuildMarked()
    {
        if (_dirty.Count == 0 || !_built || !IsVisibleInTree())
        {
            return; // while hidden (the clutter, or its level not shown) the marks wait: shown again, the squares are built then
        }

        foreach (var (cx, cy) in _dirty)
        {
            BuildChunk(cx, cy);
        }

        _dirty.Clear();
        CountPieces();
    }

    /// <summary>Drawn while the setting is on and the terrain shown; built the first time it is.</summary>
    private void ShowClutter()
    {
        var shown = _context.GroundClutter && _context.Shows(MapLayer.Terrain);
        Visible = shown;
        if (shown && !_built)
        {
            _models = ClutterModels.Instance;
            var count = _models.Count;
            _buffers = [.. Enumerable.Range(0, count).Select(_ => Array.Empty<float>())];
            _counts = new int[count];
            _chunks = new MultiMeshInstance3D?[(_map.Width + ChunkTiles - 1) / ChunkTiles, (_map.Height + ChunkTiles - 1) / ChunkTiles, count];
            _built = true;
            _dirty.Clear();
            BuildAll();
            CountPieces();
        }
    }

    /// <summary>Which tiles of this level objects stand on: those the viewer knows (all without one).</summary>
    private void Occupy()
    {
        _occupied.Clear();
        _tilesOf.Clear();
        foreach (var known in Known())
        {
            Take(known);
        }
    }

    private IEnumerable<KnownObject> Known() =>
        (_context.Viewer is { } viewer ? _context.State.Memory.Of(viewer) : _context.State.Objects.Select(KnownObject.Of))
        .Where(k => k.Position.Level == _level);

    private void Take(KnownObject known, bool mark = true)
    {
        var tiles = known.Footprint.OccupiedCells.Select(c => known.Position.Offset(c.Dx, c.Dy)).ToList();
        _tilesOf[known.Id] = tiles;
        foreach (var tile in tiles)
        {
            _occupied[tile] = _occupied.GetValueOrDefault(tile) + 1;
        }

        if (mark)
        {
            Mark(tiles);
        }
    }

    /// <summary>A new viewer: mark the changed occupied cells and any runners that can reach them.</summary>
    private void Reoccupy()
    {
        var before = new HashSet<MapPosition>(_occupied.Keys);
        _occupied.Clear();
        _tilesOf.Clear();
        foreach (var known in Known())
        {
            Take(known, mark: false);
        }

        Mark(before.Where(tile => !_occupied.ContainsKey(tile)));
        Mark(_occupied.Keys.Where(tile => !before.Contains(tile)));
    }

    private void ReoccupyLive(MapObjectId id)
    {
        if (_context.Viewer is null)
        {
            Reoccupy(id);
        }
    }

    /// <summary>The object's tiles are freed and, if it is still known on this level, taken again where it stands now.</summary>
    private void Reoccupy(MapObjectId id)
    {
        if (_tilesOf.Remove(id, out var old))
        {
            foreach (var tile in old)
            {
                if (_occupied.GetValueOrDefault(tile) <= 1)
                {
                    _occupied.Remove(tile);
                }
                else
                {
                    _occupied[tile]--;
                }
            }

            Mark(old);
        }

        var known = _context.Viewer is { } viewer
            ? _context.State.Memory.Get(viewer, id)
            : _context.State.FindObject(id) is { } live ? KnownObject.Of(live) : null;
        if (known is not null && known.Position.Level == _level)
        {
            Take(known);
        }
    }

    private void Mark(IEnumerable<MapPosition> tiles)
    {
        foreach (var tile in tiles)
        {
            if (tile.Level == _level && _map.Contains(tile))
            {
                MarkTiles(tile.X, tile.Y, tile.X, tile.Y);
            }
        }
    }

    private void MarkTiles(int left, int top, int right, int bottom)
    {
        // A runner belongs to its root's chunk even where its leaves reach into the next one.
        left -= GroundCover.Reach;
        top -= GroundCover.Reach;
        right += GroundCover.Reach;
        bottom += GroundCover.Reach;
        var (width, height) = (_chunks.GetLength(0), _chunks.GetLength(1));
        for (var cy = Math.Max(0, top / ChunkTiles); cy <= Math.Min(height - 1, Math.Max(0, bottom) / ChunkTiles); cy++)
        {
            for (var cx = Math.Max(0, left / ChunkTiles); cx <= Math.Min(width - 1, Math.Max(0, right) / ChunkTiles); cx++)
            {
                _dirty.Add((cx, cy));
            }
        }
    }

    /// <summary>
    /// Every square: their pieces worked out side by side on the thread pool (they read the map, the ground and the tiles taken only), each in
    /// arrays of its own, then their nodes made on the main thread (ADR-533).
    /// </summary>
    private void BuildAll()
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var (width, height, count) = (_chunks.GetLength(0), _chunks.GetLength(1), _models!.Count);
        var built = new (float[][] Buffers, int[] Counts)[width * height];
        Parallel.For(0, built.Length, i =>
        {
            (float[][], int[]) square = ([.. Enumerable.Range(0, count).Select(_ => Array.Empty<float>())], new int[count]);
            Pieces(i % width, i / width, square.Item1, square.Item2);
            built[i] = square;
        });
        for (var i = 0; i < built.Length; i++)
        {
            Show(i % width, i / width, built[i].Buffers, built[i].Counts);
        }

        BuildMs += System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }

    /// <summary>The square's pieces, by model, each standing on the ground where it is, turned about the up axis and sized.</summary>
    private void BuildChunk(int cx, int cy)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        Pieces(cx, cy, _buffers, _counts);
        Show(cx, cy, _buffers, _counts);
        BuildMs += System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }

    /// <summary>The square's pieces written into <paramref name="buffers"/> (grown as needed), by model, and how many into <paramref name="counts"/>.</summary>
    private void Pieces(int cx, int cy, float[][] buffers, int[] counts)
    {
        var models = _models!;
        Array.Clear(counts);
        Span<GrassPatch> patches = stackalloc GrassPatch[GroundCover.MaxGrass];
        Span<System.Numerics.Vector2> vine = stackalloc System.Numerics.Vector2[GroundCover.MaxPoints];
        for (var y = cy * ChunkTiles; y < Math.Min(_map.Height, (cy + 1) * ChunkTiles); y++)
        {
            for (var x = cx * ChunkTiles; x < Math.Min(_map.Width, (cx + 1) * ChunkTiles); x++)
            {
                var tile = new MapPosition(x, y, _level);
                if (_occupied.ContainsKey(tile))
                {
                    continue;
                }

                var terrain = _map.GetTerrain(tile);
                foreach (var piece in GroundClutter.On(_map, tile))
                {
                    var k = models.Select(terrain, piece, cx, cy);
                    var transform = Place(tile, terrain, models[k], piece);
                    var shade = 0.73f + (0.34f * piece.Shade);
                    Write(k, transform.Basis, transform.Origin, new Color(shade, shade, shade));
                }

                var count = GroundCover.Grass(_map, tile, false, patches);
                foreach (var patch in patches[..count])
                {
                    var origin = Ground(patch.X, patch.Y);
                    var basis = new Basis(Vector3.Up, patch.Turn).Scaled(Vector3.One * patch.Size);
                    Write(models.Grass, basis, origin, Palette.GrassBlades(terrain, patch.Shade));
                }

                var points = GroundCover.Vine(_map, tile, _occupied, vine);
                if (points > 0)
                {
                    var start = Joint(vine[0]);
                    for (var i = 1; i < points; i++)
                    {
                        var end = Joint(vine[i]);
                        var along = end - start;
                        var width = along.Cross(Vector3.Up).Normalized();
                        var taper = 1f - (0.54f * i / points) - (0.10f * MathF.Sin(i * 2.6f));
                        var basis = new Basis(along, width.Cross(along).Normalized() * taper, width * taper);
                        var tint = new Color(0.048f, 0.19f, 0.059f).Lerp(new Color(0.42f, 0.57f, 0.092f), 1f - taper);
                        Write(models.Vine, basis, start, tint);
                        start = end;
                    }
                }
            }
        }

        Vector3 Joint(System.Numerics.Vector2 p) => Ground(p.X, p.Y) + (Vector3.Up * 0.016f);

        void Write(int k, Basis basis, Vector3 origin, Color colour)
        {
            var at = counts[k]++ * Stride;
            if (buffers[k].Length < at + Stride)
            {
                Array.Resize(ref buffers[k], Math.Max(buffers[k].Length * 2, 8 * Stride));
            }

            var buffer = buffers[k].AsSpan(at, Stride);
            (buffer[0], buffer[1], buffer[2], buffer[3]) = (basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X);
            (buffer[4], buffer[5], buffer[6], buffer[7]) = (basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y);
            (buffer[8], buffer[9], buffer[10], buffer[11]) = (basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z);
            (buffer[12], buffer[13], buffer[14], buffer[15]) = (colour.R, colour.G, colour.B, colour.A);
        }
    }

    private Vector3 Ground(float x, float y)
    {
        var (wx, wz) = (x * MapSpace.TileSize, y * MapSpace.TileSize);
        return new Vector3(wx, MapSpace.GroundY(_map, _level, wx, wz), wz);
    }

    private Transform3D Place(MapPosition tile, TerrainType terrain, ClutterModels.Model model, ClutterPiece piece)
    {
        // Keep the rotated footprint inside the open tile, even for the widest litter on a ridge.
        var span = new Vector2(model.Size.X, model.Size.Z).Length();
        var scale = Math.Min(piece.Scale * model.Scale, 0.88f / Math.Max(0.01f, span));
        var freedom = Math.Min(GroundClutter.Spread, 0.49f - (0.5f * span * scale)) / GroundClutter.Spread;
        var origin = Ground(tile.X + (freedom * piece.X), tile.Y + (freedom * piece.Y));
        var basis = new Basis(Vector3.Up, piece.Turn * Mathf.Tau).Scaled(Vector3.One * scale);
        if (terrain == TerrainType.ShallowWater)
        {
            origin.Y = Math.Max(origin.Y, MapSpace.WaterY(_level) - 0.003f);
        }
        else
        {
            var normal = MapSpace.GroundNormal(_map, _level, origin.X, origin.Z);
            basis = new Basis(new Quaternion(Vector3.Up, normal)) * basis;
            origin.Y -= Math.Min(0.012f, model.Size.Y * scale * 0.13f);
        }

        return new Transform3D(basis, origin);
    }

    /// <summary>The square's nodes, one a model with pieces, given the pieces <see cref="Pieces"/> wrote.</summary>
    private void Show(int cx, int cy, float[][] buffers, int[] counts)
    {
        var models = _models!;
        for (var k = 0; k < models.Count; k++)
        {
            var count = counts[k];
            var node = _chunks[cx, cy, k];
            if (count == 0)
            {
                if (node is not null && node.Multimesh.InstanceCount != 0)
                {
                    node.Multimesh.InstanceCount = 0;
                }

                continue;
            }

            if (node is null)
            {
                node = new MultiMeshInstance3D
                {
                    Name = $"Clutter{cx}_{cy}_{k}",
                    Multimesh = new MultiMesh
                    {
                        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = models[k].Mesh,
                    },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = k == models.Grass ? 26f : RangeEnd,
                    VisibilityRangeEndMargin = 2f,
                };
                AddChild(node);
                _chunks[cx, cy, k] = node;
            }

            var multimesh = node.Multimesh;
            if (multimesh.InstanceCount != count)
            {
                multimesh.InstanceCount = count; // a new count makes the buffer again; the same count keeps it (ADR-533)
            }

            RenderingServer.MultimeshSetBuffer(multimesh.GetRid(), buffers[k].AsSpan(0, count * Stride)); // no array of its own per square
        }
    }

    private void CountPieces()
    {
        var count = 0;
        foreach (var node in _chunks)
        {
            count += node?.Multimesh.InstanceCount ?? 0;
        }

        PieceCount = count;
    }
}
