using System.Runtime.InteropServices;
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
/// The ground clutter of one level (RMG-20, ADR-425, ADR-625): the pieces <see cref="PlantCommunities"/> puts on each open tile, standing on the ground
/// where the terrain view draws it. A look only: it never blocks, and the fog's pass hides it on hidden tiles like the ground. Tiles an
/// object the viewer knows stands on stay bare apart from the outer edges of site foundations.
/// </summary>
/// <remarks>
/// Each model uses one <see cref="MultiMesh"/> per square, split into quadrants at close zoom (ADR-853), so a 192 map's tens of
/// thousands of pieces are a few draw calls near the camera: a square past <see cref="RangeEnd"/> is not drawn, and none casts a shadow.
/// A change of terrain, roads, rivers, heights or objects marks the squares it reaches (a new viewer, those where it knows a tile taken or
/// free otherwise), which are built again once in the next frame. While
/// <see cref="MapViewContext.GroundClutter"/> is off or the editor hides the terrain, nothing is built; while the level is not shown, the marked
/// squares wait until it is.
/// </remarks>
public partial class GroundClutterView : Node3D
{
    /// <summary>The side of a square of clutter, in tiles.</summary>
    public const int ChunkTiles = CoverRegions.ChunkTiles;

    /// <summary>How far from the camera a square's clutter is drawn, in world units.</summary>
    public const float RangeEnd = 34f;
    public const float FadeMargin = 3.5f;
    // ground_cover flattens at 25. Start fading only once the nearest corner has flattened.
    private const float GrassRange = 25f + ChunkTiles * MapSpace.TileSize * 0.707107f + FadeMargin;

    private const int Stride = 16; // a Transform3D's 12 floats, row by row with the origin last in each, then the colour's 4

    private ClutterModels? _models;

    private readonly Dictionary<MapPosition, int> _occupied = [];
    private readonly Dictionary<MapPosition, (MapObjectId Id, SiteVerge Edge)> _walls = [];
    private readonly Dictionary<MapPosition, CoverEdge> _scenery = [];
    private readonly Dictionary<MapObjectId, (List<MapPosition> Tiles, CoverEdge Influence)> _tilesOf = [];
    private readonly Dictionary<MapObjectDefinition, CoverEdge> _influences = new(ReferenceEqualityComparer.Instance);
    private bool[] _seen = [];
    private Func<MapPosition, bool>? _explored;
    private (bool Roads, bool Rivers, bool Scenery, bool Verges) _layers;
    internal CoverSurface Surface { get; init; } = null!;
    internal SiteTracks Tracks { get; init; } = null!;
    private ShaderMaterial? _grass;
    private readonly HashSet<(int X, int Y)> _dirty = [];

    /// <summary>A square's instances by model while it is built (<see cref="Stride"/> floats each), and how many; reused square after square.</summary>
    private readonly List<(float[][] Buffers, int[] Counts)> _work = [];
    private MultiMeshInstance3D?[,,] _chunks = new MultiMeshInstance3D?[0, 0, 0];
    private MapViewContext _context = null!;
    private AdventureMap _map = null!;
    private int _level;
    private bool _built;

    public override void _EnterTree() => SceneryBatch.Track(this);

    public override void _ExitTree() => SceneryBatch.Untrack(this);

    internal void ReleaseResources()
    {
        _flights.Clear();
        _density.Clear();
        foreach (var chunk in _chunks) Release(chunk);
        foreach (var parts in _parts.Values)
        {
            foreach (var part in parts) Release(part);
        }
        _parts.Clear();
        _grass?.Dispose();

        static void Release(MultiMeshInstance3D? chunk)
        {
            if (chunk is not null)
            {
                // The batch belongs to this level. Its model mesh belongs to the shared pack.
                var batch = chunk.Multimesh;
                chunk.Multimesh = null;
                chunk.MaterialOverride = null;
                batch?.Dispose();
            }
        }
    }

    /// <summary>Pieces built on the level before density and range culling (for the editor's timing).</summary>
    public int PieceCount { get; private set; }

    /// <summary>How long building the level's squares has taken in all, in milliseconds (for the editor's timing).</summary>
    public double BuildMs { get; private set; }

    private readonly Queue<(int X, int Y)> _later = [];

    public void Bind(MapViewContext context, int level, CornerArea? first = null)
    {
        _context = context;
        _map = context.State.Map;
        _level = level;
        _seen = new bool[_map.Width * _map.Height];
        RefreshExploration();
        Occupy();
        ShowClutter(first);

        this.WhileInTree(
            () =>
            {
                context.GroundClutterChanged += ShowClutter;
                Tracks.WearChanged += MarkPath;
                context.HiddenChanged += ShowClutter;
                context.ViewerChanged += Reoccupy;
                context.AtmosphereChanged += RefreshFlights;
                context.GroundQualityChanged += RefreshFlights;
                context.GroundQualityChanged += ShowClutter;
            },
            () =>
            {
                context.GroundClutterChanged -= ShowClutter;
                Tracks.WearChanged -= MarkPath;
                context.HiddenChanged -= ShowClutter;
                context.ViewerChanged -= Reoccupy;
                context.AtmosphereChanged -= RefreshFlights;
                context.GroundQualityChanged -= RefreshFlights;
                context.GroundQualityChanged -= ShowClutter;
            });

        var events = context.Events;
        this.SubscribeWhileInTree<SightChanged>(events, e =>
        {
            if (e.Player == _context.Viewer) RefreshFlights(e.Entered, e.Left);
        });
        this.SubscribeWhileInTree<TilesRevealed>(events, e =>
        {
            if (e.Player == _context.Viewer)
            {
                foreach (var p in e.Positions)
                {
                    if (p.Level == _level && _map.Contains(p) && _context.IsExplored(p))
                    {
                        _seen[(p.Y * _map.Width) + p.X] = true;
                        MarkTiles(p.X, p.Y, p.X, p.Y);
                    }
                }
            }
        });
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
            // First enable can make the layer visible just before ShowClutter builds it.
            if (IsVisibleInTree())
            {
                SceneryBatch.Refresh(GetViewport());
            }
        }
    }

    private void BuildMarked()
    {
        if (_dirty.Count == 0 || !_built || !IsVisibleInTree())
        {
            return; // while hidden (the clutter, or its level not shown) the marks wait: shown again, the squares are built then
        }

        Rebuild();
    }

    /// <summary>Drawn while the setting is on and the terrain shown; built the first time it is.</summary>
    private void ShowClutter() => ShowClutter(null);

    internal bool BuildMore()
    {
        for (var i = 0; i < 12 && _later.TryDequeue(out var chunk); i++)
        {
            _dirty.Add(chunk);
        }
        // Build even under a hidden level: otherwise showing it flushes every queued chunk at once.
        if (_dirty.Count > 0 && _built && Visible)
        {
            Rebuild();
        }
        return _later.Count > 0;
    }

    internal void BuildArea(CornerArea area)
    {
        var remaining = _later.Count;
        while (remaining-- > 0 && _later.TryDequeue(out var chunk))
        {
            var (x, y) = chunk;
            var bounds = new CornerArea(x * ChunkTiles, y * ChunkTiles, (x + 1) * ChunkTiles, (y + 1) * ChunkTiles);
            if (area.Overlaps(bounds))
            {
                _dirty.Add(chunk);
            }
            else
            {
                _later.Enqueue(chunk);
            }
        }

        BuildMarked();
    }

    private void ShowClutter(CornerArea? first)
    {
        var shown = _context.GroundClutter && _context.Shows(MapLayer.Terrain);
        var layers = (_context.Shows(MapLayer.Roads), _context.Shows(MapLayer.Rivers), _context.Shows(MapLayer.Scenery),
            !_context.LowGround && _context.Shows(MapLayer.Objects));
        if (_built && _layers != layers)
        {
            MarkTiles(0, 0, _map.Width - 1, _map.Height - 1);
        }

        _layers = layers;
        Surface.Visible(shown);
        Visible = shown;
        if (shown && !_built)
        {
            _models = ClutterModels.For(_context.ModelQuality);
            if (_context.Viewer is not null)
            {
                AddChild(_wideCover = new Node3D { Name = "WideCover" });
                AddChild(_closeCover = new Node3D { Name = "CloseCover", Visible = false });
            }
            var count = _models.Count;
            _chunks = new MultiMeshInstance3D?[(_map.Width + ChunkTiles - 1) / ChunkTiles, (_map.Height + ChunkTiles - 1) / ChunkTiles, count];
            _built = true;
            _dirty.Clear();
            Surface.Allocate();
            MarkTiles(0, 0, _map.Width - 1, _map.Height - 1);
            if (first is { } area)
            {
                foreach (var chunk in _dirty)
                {
                    var (x, y) = chunk;
                    if (!area.Overlaps(new CornerArea(x * ChunkTiles, y * ChunkTiles, (x + 1) * ChunkTiles, (y + 1) * ChunkTiles)))
                    {
                        _later.Enqueue(chunk);
                    }
                }
                _dirty.ExceptWith(_later);
            }
            Rebuild();
        }
    }

    /// <summary>Which tiles of this level objects stand on: those the viewer knows (all without one).</summary>
    private void Occupy()
    {
        _occupied.Clear();
        _walls.Clear();
        _scenery.Clear();
        _tilesOf.Clear();
        foreach (var known in Known())
        {
            Take(known, mark: false);
        }
    }

    private IEnumerable<KnownObject> Known() =>
        (_context.Viewer is { } viewer ? _context.State.Memory.Of(viewer) : _context.State.Objects.Select(KnownObject.Of))
        .Where(k => k.Position.Level == _level);

    private void Take(KnownObject known, bool mark = true)
    {
        var tiles = known.Footprint.OccupiedCells.Select(c => known.Position.Offset(c.Dx, c.Dy)).ToList();
        if (!_influences.TryGetValue(known.Definition, out var influence))
        {
            influence = CoverSite.Influence(known.Definition);
            _influences.Add(known.Definition, influence);
        }

        _tilesOf[known.Id] = (tiles, influence);
        foreach (var (tile, edge) in SiteVerge.Walls(known))
        {
            _walls[tile] = (known.Id, edge);
        }
        foreach (var tile in tiles)
        {
            _occupied[tile] = _occupied.GetValueOrDefault(tile) + 1;
            if (influence != CoverEdge.None)
            {
                _scenery[tile] = influence;
            }
        }

        if (mark)
        {
            Mark(tiles);
        }
    }

    // Keep an immutable view of explored cells for the workers. Only reveals and viewer changes alter it.
    private void RefreshExploration()
    {
        _explored = _context.Viewer is null ? null : IsExplored;
        foreach (var tile in _map.Positions(_level))
        {
            var index = (tile.Y * _map.Width) + tile.X;
            var seen = _context.IsExplored(tile);
            if (_seen[index] != seen)
            {
                _seen[index] = seen;
                if (_built)
                {
                    MarkTiles(tile.X, tile.Y, tile.X, tile.Y);
                }
            }
        }

        bool IsExplored(MapPosition p) => _map.Contains(p) && _seen[(p.Y * _map.Width) + p.X];
    }

    /// <summary>A new viewer: mark changed cells, including a remembered tree replaced by a stone.</summary>
    private void Reoccupy()
    {
        RefreshExploration();
        RefreshFlights();
        var before = new Dictionary<MapPosition, int>(_occupied);
        var edges = new Dictionary<MapPosition, CoverEdge>(_scenery);
        var walls = new Dictionary<MapPosition, (MapObjectId, SiteVerge)>(_walls);
        Occupy();
        Mark(before.Keys.Where(tile => before[tile] != _occupied.GetValueOrDefault(tile)));
        Mark(_occupied.Keys.Where(tile => !before.ContainsKey(tile)));
        Mark(edges.Keys.Where(p => edges[p] != _scenery.GetValueOrDefault(p)));
        Mark(_scenery.Keys.Where(p => !edges.ContainsKey(p)));
        Mark(walls.Keys.Where(p => walls[p] != _walls.GetValueOrDefault(p)));
        Mark(_walls.Keys.Where(p => !walls.ContainsKey(p)));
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
            foreach (var tile in old.Tiles)
            {
                if (old.Influence != CoverEdge.None)
                {
                    _scenery.Remove(tile);
                }

                if (_walls.TryGetValue(tile, out var wall) && wall.Id == id) _walls.Remove(tile);
                if (_occupied.GetValueOrDefault(tile) <= 1)
                {
                    _occupied.Remove(tile);
                }
                else
                {
                    _occupied[tile]--;
                }
            }

            Mark(old.Tiles);
        }

        var known = _context.Viewer is { } viewer
            ? _context.State.Memory.Get(viewer, id)
            : _context.State.FindObject(id) is { } live ? KnownObject.Of(live) : null;
        if (known is not null && known.Position.Level == _level)
        {
            Take(known);
        }
    }

    private void MarkPath(EntrancePath path)
    {
        if (!_built) return;
        var (lo, hi) = path.Bounds();
        MarkTiles(Mathf.FloorToInt(lo.X), Mathf.FloorToInt(lo.Y), Mathf.CeilToInt(hi.X), Mathf.CeilToInt(hi.Y), 0);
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

    private void MarkTiles(int left, int top, int right, int bottom, int? margin = null)
    {
        // A runner belongs to its root's chunk even where its leaves reach into the next one.
        var reach = margin ?? Math.Max(GroundCover.Reach, GroundTrails.Reach);
        left -= reach;
        top -= reach;
        right += reach;
        bottom += reach;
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
    /// Compute independent squares on workers and submit their buffers on the main thread (ADR-533).
    /// Reuse a small batch of buffers across brush strokes and bound scratch space on large maps.
    /// </summary>
    private void Rebuild()
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var count = _models!.Count;
        foreach (var batch in _dirty.Chunk(32))
        {
            while (_work.Count < batch.Length)
            {
                _work.Add(([.. Enumerable.Range(0, count).Select(_ => Array.Empty<float>())], new int[count]));
            }

            void Build(int i) => Pieces(batch[i].X, batch[i].Y, _work[i].Buffers, _work[i].Counts);
            if (batch.Length == 1)
            {
                Build(0);
            }
            else
            {
                Parallel.For(0, batch.Length, Build);
            }

            for (var i = 0; i < batch.Length; i++)
            {
                Show(batch[i].X, batch[i].Y, _work[i].Buffers, _work[i].Counts);
            }
        }

        Surface.Upload(_dirty);
        _dirty.Clear();
        BuildMs += System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }

    /// <summary>The square's pieces written into <paramref name="buffers"/> (grown as needed), by model, and how many into <paramref name="counts"/>.</summary>
    private void Pieces(int cx, int cy, float[][] buffers, int[] counts)
    {
        var models = _models!;
        Array.Clear(counts);
        var scatter = new CommunityPiece[GroundClutter.MaxPerTile];
        var plants = new SiteVerge.Plant[SiteVerge.MaxPlants];
        Span<GrassBladePatch> patches = stackalloc GrassBladePatch[GroundCover.MaxGrass];
        Span<System.Numerics.Vector2> path = stackalloc System.Numerics.Vector2[Math.Max(GroundCover.MaxPoints, GroundTrails.MaxPoints)];
        for (var y = cy * ChunkTiles; y < Math.Min(_map.Height, (cy + 1) * ChunkTiles); y++)
        {
            for (var x = cx * ChunkTiles; x < Math.Min(_map.Width, (cx + 1) * ChunkTiles); x++)
            {
                var tile = new MapPosition(x, y, _level);
                if (!_seen[(y * _map.Width) + x] || !GroundClutter.Open(_map, tile, _occupied.ContainsKey(tile)) ||
                    _map.GetTerrain(tile) is TerrainType.Water or TerrainType.Rock)
                {
                    Surface.Clear(x, y);
                    if (_layers.Verges && _walls.TryGetValue(tile, out var wall))
                    {
                        var growth = wall.Edge.Scatter(_map, tile, _occupied, _explored, plants);
                        foreach (var plant in plants.AsSpan(0, growth))
                        {
                            var k = models.IndexOf(plant.Model);
                            var size = models[k].Size;
                            var scale = Math.Min(plant.Width / Math.Max(size.X, size.Z), .31f / size.Y);
                            var basis = new Basis(Vector3.Up, plant.Turn * Mathf.Tau).Scaled(Vector3.One * scale);
                            var at = Ground(plant.X, plant.Y) - (Vector3.Up * .018f);
                            Write(k, basis, at, new Color(.84f, .86f, .75f));
                        }
                    }
                    continue;
                }

                var terrain = _map.GetTerrain(tile);
                var site = CoverSite.At(_map, tile, _occupied, _scenery, _explored, _layers.Roads, _layers.Rivers, _layers.Scenery);
                var colony = PlantCommunities.At(_map, tile, site);
                Surface.Paint(x, y, site, colony);
                if (_layers.Scenery && LandscapeHistory.At(_map, tile, site, false, out var turn, out var offset) is { } remnant)
                {
                    Surface.Weather(x, y, remnant, turn, offset);
                    var shift = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * (offset * .45f);
                    var origin = Ground(x + shift.X, y + shift.Y);
                    var normal = MapSpace.GroundNormal(_map, _level, origin.X, origin.Z);
                    var basis = new Basis(new Quaternion(Vector3.Up, normal)) * new Basis(Vector3.Up, turn);
                    var tint = terrain switch
                    {
                        TerrainType.Sand or TerrainType.Beach => new Color(1f, .84f, .62f),
                        TerrainType.Snow => new Color(.86f, .93f, 1f),
                        _ => new Color(.81f, .82f, .74f),
                    };
                    var size = 1f - (.58f * Math.Abs(offset));
                    Write(models.History(remnant), basis.Scaled(Vector3.One * size), origin, tint);
                    if (remnant is not (Remnant.Wash or Remnant.Slide or Remnant.Foundation)) continue;
                }

                var pieces = PlantCommunities.Scatter(_map, tile, site, colony, scatter);
                if (_explored is not null && pieces > 0 && MeadowMotion.Flight(tile, terrain, colony.Habitat, scatter[0].Piece.Kind) is { } flight)
                {
                    var origin = Ground(x, y);
                    if (terrain == TerrainType.ShallowWater) origin.Y = Math.Max(origin.Y, MapSpace.WaterY(_level));
                    Write(models.Flight, Basis.Identity, origin, new Color((int)flight * 0.5f, scatter[0].Piece.Turn, 0));
                }
                foreach (var item in scatter.AsSpan(0, pieces))
                {
                    var piece = item.Piece;
                    var k = models.Select(terrain, site, item, cx, cy);
                    var transform = Place(tile, terrain, models[k], piece);
                    if (Tracks.WornAt(transform.Origin)) continue;
                    var shade = 0.73f + (0.34f * piece.Shade);
                    Write(k, transform.Basis, transform.Origin, new Color(shade, shade, shade));
                    Surface.Shade(x, y, transform.Origin.X / MapSpace.TileSize, transform.Origin.Z / MapSpace.TileSize, piece.Scale);
                }

                var count = PlantCommunities.Grass(_map, tile, site, colony, patches);
                foreach (var (patch, form) in patches[..count])
                {
                    var origin = Ground(patch.X, patch.Y);
                    var basis = new Basis(Vector3.Up, patch.Turn).Scaled(Vector3.One * patch.Size);
                    Write(models.Grass(form), basis, origin, Palette.GrassBlades(terrain, patch.Shade, form));
                    Surface.Shade(x, y, patch.X, patch.Y, patch.Size * 0.48f);
                }

                var points = GroundTrails.Trace(_map, tile, site, colony, _occupied, path, out var kind, _explored);
                if (points != 0)
                {
                    Follow(path[..points], models.Trail(kind), site.Slope);
                }
                else
                {
                    points = GroundCover.Vine(_map, tile, _occupied, path, _explored);
                    if (points != 0)
                    {
                        Follow(path[..points], models.Vine, site.Slope);
                    }
                }
            }
        }

        void Follow(ReadOnlySpan<System.Numerics.Vector2> joints, int model, float slope)
        {
            var vine = model == models.Vine;
            var lift = Vector3.Up * (vine ? 0.016f : 0.008f);
            var start = Ground(joints[0].X, joints[0].Y) + lift;
            for (var i = 1; i < joints.Length; i++)
            {
                var end = Ground(joints[i].X, joints[i].Y) + lift;
                var along = end - start;
                var up = slope > 0.08f ? MapSpace.GroundNormal(_map, _level, start.X, start.Z) : Vector3.Up;
                var width = along.Cross(up).Normalized();
                var taper = 1f - (0.54f * i / joints.Length) - (0.07f * MathF.Sin(i * 2.6f));
                var flip = !vine && i % 3 == 2 ? -1 : 1;
                var basis = new Basis(along, width.Cross(along).Normalized() * taper, width * taper * flip);
                var shade = 0.98f + (0.15f * MathF.Sin((end.X * 5.2f) + (end.Z * 4.7f)));
                var tint = vine ? new Color(0.048f, 0.19f, 0.059f).Lerp(new Color(0.42f, 0.57f, 0.092f), 1f - taper)
                    : new Color(shade, shade, shade);
                Write(model, basis, start, tint);
                start = end;
            }
        }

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

    private readonly CoverRegions _regions = new();
    private readonly Dictionary<MultiMeshInstance3D, MultiMeshInstance3D?[]> _parts = [];
    private Node3D? _closeCover;
    private Node3D? _wideCover;

    // Keep the 16-tile build grid, model choices and dirty marks. Only separate
    // draws for models that cross a midpoint. Flights keep their sight anchors.
    private void Show(int cx, int cy, float[][] buffers, int[] counts)
    {
        var models = _models!;
        for (var k = 0; k < models.Count; k++)
        {
            var count = counts[k];
            ref var node = ref _chunks[cx, cy, k];
            if (count == 0 && node is null) continue;

            var data = buffers[k].AsSpan(0, count * Stride);
            var split = _wideCover is not null && k != models.Flight &&
                _regions.Partition(MemoryMarshal.Cast<float, System.Numerics.Matrix4x4>(data), cx, cy, MapSpace.TileSize);
            node ??= CreateGroup(split ? _wideCover! : this, $"Clutter{cx}_{cy}_{k}", k);
            PieceCount += count - node.Multimesh.InstanceCount;
            if (!_parts.TryGetValue(node, out var parts) && split)
            {
                if (node.GetParent() != _wideCover) node.Reparent(_wideCover!, false);
                _parts.Add(node, parts = new MultiMeshInstance3D?[CoverRegions.Groups]);
            }

            // Refresh both sizes even while one is hidden. A previously split
            // model may now occupy only one quadrant or have no pieces left.
            if (parts is not null)
            {
                for (var q = 0; q < parts.Length; q++)
                {
                    var records = _regions.Group(q);
                    if (records.IsEmpty && parts[q] is null) continue;
                    var part = parts[q] ??= CreateGroup(_closeCover!, $"CloseClutter{cx}_{cy}_{k}_{q}", k);
                    Upload(part, k, MemoryMarshal.Cast<System.Numerics.Matrix4x4, float>(records), _regions.Highest);
                }
            }

            Upload(node, k, data, float.NegativeInfinity);
        }
    }

    private MultiMeshInstance3D CreateGroup(Node3D parent, string name, int k)
    {
        var models = _models!;
        MultiMeshInstance3D node = models[k].Bias > 0 ? new SceneryBatch() : new MultiMeshInstance3D();
        node.Name = name;
        node.Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = models[k].Mesh,
        };
        node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        node.VisibilityRangeEnd = models.IsGrass(k) ? GrassRange : RangeEnd;
        node.VisibilityRangeEndMargin = FadeMargin;
        node.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
        if (models.IsGrass(k))
        {
            if (_grass is null)
            {
                _grass = (ShaderMaterial)models[k].Mesh.SurfaceGetMaterial(0).Duplicate();
                Tracks.Bind(_grass);
            }

            node.MaterialOverride = _grass;
        }

        parent.AddChild(node);
        if (models[k].DensitySide > 0)
        {
            _density.Add(node, new CoverBatch(node, models[k], k));
            if (OS.IsDebugBuild()) node.SetMeta("density_family", models[k].Family);
        }

        return node;
    }

    private void Upload(MultiMeshInstance3D node, int k, Span<float> data, float highest)
    {
        var models = _models!;
        var multimesh = node.Multimesh;
        var count = data.Length / Stride;
        if (multimesh.InstanceCount != count) multimesh.InstanceCount = count;
        if (k == models.Flight)
        {
            node.ExtraCullMargin = 1f;
            _flights[node] = data.ToArray();
            ShowFlights(node, _flights[node]);
            return;
        }

        if (models[k].DensitySide > 0)
        {
            _density[node].Order(data, _level, _coverPixels, _eyeHeight, highest);
        }

        if (count > 0)
        {
            if (node is SceneryBatch adaptive) FitCover(adaptive, models[k], data);
            RenderingServer.MultimeshSetBuffer(multimesh.GetRid(), data);
        }
    }
}
