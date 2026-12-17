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

    /// <summary>
    /// The clutter models, read the first time a level draws: always from the light texture set (ADR-552), whatever the graphics level or the
    /// editor's preference, since a piece is drawn about half a tile wide and every catalog piece is loaded whether a map uses it or not
    /// (ADR-562).
    /// </summary>
    private static ClutterModels? SharedModels;

    private static object? SharedModelsLock;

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
            _models = LazyInitializer.EnsureInitialized(ref SharedModels, ref SharedModelsLock, () => new ClutterModels(BuildMeshes(), ModelTextureSets.Light));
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

    /// <summary>A new viewer: only the tiles taken or freed by what it knows otherwise are marked (a tile's clutter depends on nothing else).</summary>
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
                _dirty.Add((tile.X / ChunkTiles, tile.Y / ChunkTiles));
            }
        }
    }

    private void MarkTiles(int left, int top, int right, int bottom)
    {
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
        for (var y = cy * ChunkTiles; y < Math.Min(_map.Height, (cy + 1) * ChunkTiles); y++)
        {
            for (var x = cx * ChunkTiles; x < Math.Min(_map.Width, (cx + 1) * ChunkTiles); x++)
            {
                var tile = new MapPosition(x, y, _level);
                var pieces = GroundClutter.On(_map, tile, _occupied.ContainsKey(tile));
                if (pieces.Count == 0)
                {
                    continue;
                }

                var terrain = _map.GetTerrain(tile);
                foreach (var piece in pieces)
                {
                    var (wx, wz) = ((x + piece.X) * MapSpace.TileSize, (y + piece.Y) * MapSpace.TileSize);
                    var k = models.Select(terrain, piece, cx, cy);
                    var model = models[k];
                    var size = piece.Scale * model.Scale;
                    var basis = Basis.FromEuler(new Vector3(0, piece.Turn * Mathf.Tau, 0)).Scaled(Vector3.One * size);
                    var origin = new Vector3(wx, MapSpace.GroundY(_map, _level, wx, wz) + (model.Lift * size), wz);
                    if (model.Place is { } local)
                    {
                        origin += basis * local.Origin;
                        basis *= local.Basis;
                    }

                    var colour = model.Tint ? Palette.ForClutter(piece.Kind, terrain, piece.Shade) : Colors.White;
                    var at = counts[k]++ * Stride;
                    if (buffers[k].Length < at + Stride)
                    {
                        Array.Resize(ref buffers[k], Math.Max(buffers[k].Length * 2, 64 * Stride));
                    }

                    var buffer = buffers[k].AsSpan(at, Stride);
                    (buffer[0], buffer[1], buffer[2], buffer[3]) = (basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X);
                    (buffer[4], buffer[5], buffer[6], buffer[7]) = (basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y);
                    (buffer[8], buffer[9], buffer[10], buffer[11]) = (basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z);
                    (buffer[12], buffer[13], buffer[14], buffer[15]) = (colour.R, colour.G, colour.B, colour.A);
                }
            }
        }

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
                    MaterialOverride = models[k].Finish,
                    Multimesh = new MultiMesh
                    {
                        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = models[k].Mesh,
                    },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = RangeEnd,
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

    /// <summary>The stand-in pieces, low and small (a tile is 1 unit): their mesh and how far its middle stands above the ground.</summary>
    private static Dictionary<ClutterKind, (Mesh Mesh, float Lift)> BuildMeshes()
    {
        var material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.9f };
        return new Dictionary<ClutterKind, (Mesh, float)>
        {
            [ClutterKind.Tuft] = (new CylinderMesh { TopRadius = 0, BottomRadius = 0.11f, Height = 0.3f, RadialSegments = 4, Rings = 0, Material = material }, 0.15f),
            [ClutterKind.Pebbles] = (new SphereMesh { Radius = 0.1f, Height = 0.08f, RadialSegments = 6, Rings = 2, Material = material }, 0.02f),
            [ClutterKind.Flower] = (new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.01f, Height = 0.18f, RadialSegments = 5, Rings = 0, Material = material }, 0.09f),
            [ClutterKind.Reed] = (new CylinderMesh { TopRadius = 0.01f, BottomRadius = 0.025f, Height = 0.5f, RadialSegments = 4, Rings = 0, Material = material }, 0.25f),
            [ClutterKind.Bone] = (new BoxMesh { Size = new Vector3(0.28f, 0.045f, 0.055f), Material = material }, 0.015f),
        };
    }
}
