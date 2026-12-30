using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The map editor's selection on the shown level (EDIT-1, ADR-250): selected tiles are tinted and outlined; a selected object, hero or
/// event cell gets an outline round its cells, and an object or hero a handle at each corner of its box. While the Select tool drags,
/// the tool also shows the marquee (<see cref="ShowMarquee"/>) or the ghost of a move or a paste (<see cref="ShowMove"/>): the cells the
/// things would take, red where they do not fit. A brush tool shows the tiles under its brush (<see cref="ShowBrush"/>), and the Link tool
/// the gates' links (<see cref="ShowLinks"/>). Redrawn when the selection, the things' places or links, the events, the ground or the
/// level change, once a frame however many events asked for it (a move of many things, a stroke's dabs). Each kind of mark is one batch of
/// boxes made once; a redraw only rewrites its instances, so a brush or a ghost can follow the pointer on every motion.
/// </summary>
public partial class SelectionView : Node3D
{
    private static readonly Color TileFill = new(0.35f, 0.65f, 1f, 0.22f);
    private static readonly Color TileEdge = new(0.45f, 0.75f, 1f, 0.9f);
    private static readonly Color ThingEdge = new(1f, 0.85f, 0.3f, 0.95f);
    private static readonly Color EventEdge = new(0.8f, 0.5f, 1f, 0.95f);
    private static readonly Color MarqueeEdge = new(1f, 1f, 1f, 0.9f);
    private static readonly Color BrushEdge = new(1f, 1f, 1f, 0.75f);
    private static readonly Color GhostFits = new(0.35f, 0.9f, 0.4f, 0.5f);
    private static readonly Color GhostBlocked = new(0.95f, 0.25f, 0.2f, 0.6f);
    private static readonly Color LinkTwoWay = new(0.3f, 0.9f, 1f, 0.95f);
    private static readonly Color LinkOneWay = new(1f, 0.55f, 0.15f, 0.95f);

    /// <summary>How high a link's arc starts above the ground, and how much it rises a tile of its length (at most <see cref="ArcTop"/>), in tiles.</summary>
    private const float ArcBase = 0.35f;
    private const float ArcRise = 0.15f;
    private const float ArcTop = 3f;

    /// <summary>A link's bar's thickness and its arrowhead's barbs' length, in tiles.</summary>
    private const float LinkWidth = 0.09f;
    private const float BarbLength = 0.45f;

    /// <summary>How thick an outline's bar is, in tiles.</summary>
    private const float EdgeWidth = 0.07f;

    /// <summary>A handle's side, in tiles.</summary>
    private const float HandleSize = 0.2f;

    /// <summary>How far above the ground the marks lie, so they do not flicker in it.</summary>
    private const float Lift = 0.06f;

    private static readonly (int Dx, int Dy)[] Sides = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    private readonly Node3D _selection = new() { Name = "Selection" };
    private readonly Node3D _marquee = new() { Name = "Marquee" };
    private readonly Node3D _ghost = new() { Name = "Ghost" };
    private readonly Node3D _brush = new() { Name = "Brush" };
    private readonly Node3D _links = new() { Name = "Links" };

    /// <summary>One box mesh (and so one material) per colour, shared by the batches of that colour.</summary>
    private readonly Dictionary<Color, BoxMesh> _meshes = [];

    // The batches, made once: a redraw rewrites their instances (a brush follows the pointer on every motion).
    private Boxes _tileFill = null!;
    private Boxes _tileEdge = null!;
    private Boxes _thingEdge = null!;
    private Boxes _handles = null!;
    private Boxes _eventEdge = null!;
    private Boxes _marqueeEdge = null!;
    private Boxes _ghostFits = null!;
    private Boxes _ghostBlocked = null!;
    private Boxes _brushEdge = null!;
    private Boxes _linkTwoWay = null!;
    private Boxes _linkOneWay = null!;
    private bool _showLinks;
    private IReadOnlyCollection<MapPosition>? _brushTiles;
    private MapViewContext _context = null!;
    private MapSelection _selected = null!;
    private TileArea? _marqueeArea;
    private MoveCheck? _move;

    public void Bind(MapViewContext context, MapSelection selection)
    {
        _context = context;
        _selected = selection;
        AddChild(_selection);
        AddChild(_marquee);
        AddChild(_ghost);
        AddChild(_brush);
        AddChild(_links);
        _tileFill = new Boxes(_selection, MeshOf(TileFill));
        _tileEdge = new Boxes(_selection, MeshOf(TileEdge));
        _thingEdge = new Boxes(_selection, MeshOf(ThingEdge));
        _handles = new Boxes(_selection, MeshOf(ThingEdge));
        _eventEdge = new Boxes(_selection, MeshOf(EventEdge));
        _marqueeEdge = new Boxes(_marquee, MeshOf(MarqueeEdge));
        _ghostFits = new Boxes(_ghost, MeshOf(GhostFits));
        _ghostBlocked = new Boxes(_ghost, MeshOf(GhostBlocked));
        _brushEdge = new Boxes(_brush, MeshOf(BrushEdge));
        _linkTwoWay = new Boxes(_links, MeshOf(LinkTwoWay));
        _linkOneWay = new Boxes(_links, MeshOf(LinkOneWay));
        this.WhileInTree(() => context.LevelChanged += RebuildAll, () => context.LevelChanged -= RebuildAll);
        new RefreshScheduler(this, RebuildAll)
            .On<SelectionChanged>(context.Events)
            .On<MapObjectMoved>(context.Events)
            .On<MapObjectChanged>(context.Events)
            .On<MapObjectPlaced>(context.Events)
            .On<MapObjectRemoved>(context.Events)
            .On<GateLinkChanged>(context.Events)
            .On<HeroRepositioned>(context.Events)
            .On<MapEventsChanged>(context.Events)
            .On<GroundHeightsChanged>(context.Events);
        RebuildSelection();
    }

    /// <summary>Shows the rectangle the Select tool drags (null: none).</summary>
    public void ShowMarquee(TileArea? area)
    {
        if (_marqueeArea != area)
        {
            _marqueeArea = area;
            RebuildMarquee();
        }
    }

    /// <summary>Outlines the tiles under a brush before it paints (null: none); those off the map or on another level are left out.</summary>
    public void ShowBrush(IReadOnlyCollection<MapPosition>? tiles)
    {
        _brushTiles = tiles;
        RebuildBrush();
    }

    /// <summary>Shows where the dragged or pasted things would land (null: nothing is being placed).</summary>
    public void ShowMove(MoveCheck? move)
    {
        _move = move;
        RebuildGhost();
    }

    /// <summary>
    /// Draws the gates' links (the Link tool, ADR-290) or stops: an arc from every linked gate to its partner with an arrowhead where a
    /// hero comes out (two-way gates cyan, so a pair has a head at each end; one-way portals orange); a gate whose partner is on the other
    /// level gets a post with an arrowhead pointing up.
    /// </summary>
    public void ShowLinks(bool show)
    {
        if (_showLinks != show)
        {
            _showLinks = show;
            RebuildLinks();
        }
    }

    private AdventureMap Map => _context.State.Map;

    private void RebuildAll()
    {
        RebuildSelection();
        RebuildMarquee();
        RebuildGhost();
        RebuildBrush();
        RebuildLinks();
    }

    private void RebuildBrush() =>
        Outline(_brushEdge, _brushTiles is { } tiles ? [.. tiles.Where(t => t.Level == _context.Level && Map.Contains(t))] : []);

    private void RebuildSelection()
    {
        var level = _context.Level;
        var state = _context.State;

        var tiles = _selected.Tiles.Where(t => t.Level == level).ToHashSet();
        Plates(_tileFill, tiles, 1f);
        Outline(_tileEdge, tiles);

        var things = new List<Transform3D>();
        var handles = new List<Transform3D>();
        foreach (var mapObject in state.Objects.Where(o => o.Position.Level == level && _selected.Contains(o.Id)))
        {
            Thing([.. mapObject.OccupiedCells().Select(c => c.Position)], things, handles);
        }

        foreach (var hero in state.Heroes.Where(h => h.Position.Level == level && _selected.Contains(h.Id)))
        {
            Thing([hero.Position], things, handles);
        }

        _thingEdge.Show(things);
        _handles.Show(handles);
        Outline(_eventEdge, [.. state.MapEvents.Set.Cells.Where(c => c.Level == level && _selected.ContainsEvent(c.Event)).Select(c => c.Position)]);
    }

    private void RebuildMarquee() =>
        Outline(_marqueeEdge, _marqueeArea is { } area && area.Level == _context.Level ? [.. area.Tiles().Where(Map.Contains)] : []);

    private void RebuildGhost()
    {
        var cells = _move is { } move ? move.Cells.Where(c => c.Position.Level == _context.Level && Map.Contains(c.Position)).ToList() : [];
        Plates(_ghostFits, [.. cells.Where(c => c.Fits).Select(c => c.Position)], 0.9f);
        Plates(_ghostBlocked, [.. cells.Where(c => !c.Fits).Select(c => c.Position)], 0.9f);
    }

    private void RebuildLinks()
    {
        var bars = new Dictionary<Color, List<Transform3D>> { [LinkTwoWay] = [], [LinkOneWay] = [] };
        if (_showLinks)
        {
            AddLinks(bars);
        }

        _linkTwoWay.Show(bars[LinkTwoWay]);
        _linkOneWay.Show(bars[LinkOneWay]);
    }

    private void AddLinks(Dictionary<Color, List<Transform3D>> bars)
    {
        var level = _context.Level;
        var state = _context.State;
        foreach (var source in state.Objects)
        {
            var (target, colour) = source switch
            {
                TwoWayGate { LinkedGate: { } partner } => (partner, LinkTwoWay),
                OneWayGateEntrance { Exit: { } exit } => (exit, LinkOneWay),
                _ => (default(MapObjectId?), default(Color)),
            };
            if (target is not { } id || state.FindObject(id) is not { } end)
            {
                continue;
            }

            var (from, to) = (source.Position.Level, end.Position.Level);
            if (from == level && to == level)
            {
                Arc(Centre(source), Centre(end), bars[colour]);
            }
            else if (from == level || to == level)
            {
                Post(Centre(from == level ? source : end), bars[colour]);
            }
        }
    }

    /// <summary>The middle of a thing's cells, on the ground.</summary>
    private Vector3 Centre(MapObject mapObject)
    {
        var cells = mapObject.OccupiedCells().Select(c => MapSpace.ToWorld(c.Position)).ToList();
        var at = cells.Aggregate(Vector3.Zero, (sum, c) => sum + c) / cells.Count;
        at.Y = MapSpace.GroundY(Map, mapObject.Position.Level, at.X, at.Z);
        return at;
    }

    /// <summary>An arc of bars from <paramref name="from"/> to <paramref name="to"/>, raised over the things between, with an arrowhead at its end.</summary>
    private static void Arc(Vector3 from, Vector3 to, List<Transform3D> bars)
    {
        var length = new Vector2(to.X - from.X, to.Z - from.Z).Length() / MapSpace.TileSize;
        if (length < 0.01f)
        {
            return;
        }

        var rise = Mathf.Min(ArcRise * length, ArcTop) * MapSpace.TileSize;
        var segments = Math.Clamp((int)(length * 2), 4, 64);
        var points = new Vector3[segments + 1];
        for (var i = 0; i <= segments; i++)
        {
            var t = (float)i / segments;
            points[i] = from.Lerp(to, t) + (Vector3.Up * ((ArcBase * MapSpace.TileSize) + (rise * 4 * t * (1 - t))));
        }

        for (var i = 0; i < segments; i++)
        {
            Bar(points[i], points[i + 1], bars);
        }

        Head(points[^1], points[^2] - points[^1], bars);
    }

    /// <summary>A post standing on a gate whose partner is on the other level, its arrowhead pointing up.</summary>
    private static void Post(Vector3 at, List<Transform3D> bars)
    {
        var top = at + (Vector3.Up * 1.6f * MapSpace.TileSize);
        Bar(at, top, bars);
        Head(top, Vector3.Down, bars);
    }

    /// <summary>An arrowhead's two barbs at <paramref name="tip"/>, leaning back along <paramref name="back"/>.</summary>
    private static void Head(Vector3 tip, Vector3 back, List<Transform3D> bars)
    {
        var barb = back.Normalized() * BarbLength * MapSpace.TileSize;
        var axis = Mathf.Abs(barb.Normalized().Dot(Vector3.Up)) > 0.99f ? Vector3.Forward : Vector3.Up;
        foreach (var turn in new[] { 0.5f, -0.5f })
        {
            Bar(tip, tip + barb.Rotated(axis, turn), bars);
        }
    }

    /// <summary>A thin bar from <paramref name="a"/> to <paramref name="b"/>.</summary>
    private static void Bar(Vector3 a, Vector3 b, List<Transform3D> bars)
    {
        var along = b - a;
        var length = along.Length();
        if (length < 0.001f)
        {
            return;
        }

        var up = Mathf.Abs((along / length).Dot(Vector3.Up)) > 0.99f ? Vector3.Forward : Vector3.Up;
        var width = LinkWidth * MapSpace.TileSize;
        bars.Add(new Transform3D(Basis.LookingAt(along / length, up).ScaledLocal(new Vector3(width, width, length)), (a + b) / 2));
    }

    /// <summary>One thing's outline (into <paramref name="edges"/>) and the handles at the corners of the box round its cells.</summary>
    private void Thing(HashSet<MapPosition> cells, List<Transform3D> edges, List<Transform3D> handles)
    {
        edges.AddRange(Edges(cells));
        var (left, right) = (cells.Min(c => c.X), cells.Max(c => c.X));
        var (top, bottom) = (cells.Min(c => c.Y), cells.Max(c => c.Y));
        var level = cells.First().Level;
        foreach (var (x, y) in new[] { (left - 0.5f, top - 0.5f), (right + 0.5f, top - 0.5f), (left - 0.5f, bottom + 0.5f), (right + 0.5f, bottom + 0.5f) })
        {
            var at = new Vector3(x * MapSpace.TileSize, 0, y * MapSpace.TileSize);
            at.Y = MapSpace.GroundY(Map, level, at.X, at.Z) + Lift + (HandleSize / 2);
            handles.Add(new Transform3D(Basis.Identity.ScaledLocal(Vector3.One * HandleSize), at));
        }
    }

    private void Outline(Boxes boxes, HashSet<MapPosition> cells) => boxes.Show(Edges(cells));

    /// <summary>A bar along every side of a cell that is not shared with another of the <paramref name="cells"/>, lying on the ground there.</summary>
    private IEnumerable<Transform3D> Edges(HashSet<MapPosition> cells)
    {
        foreach (var cell in cells)
        {
            foreach (var (dx, dy) in Sides)
            {
                if (cells.Contains(cell.Offset(dx, dy)) || !Map.Contains(cell))
                {
                    continue;
                }

                var along = dx == 0 ? new Vector3(MapSpace.TileSize, EdgeWidth, EdgeWidth) : new Vector3(EdgeWidth, EdgeWidth, MapSpace.TileSize);
                var at = MapSpace.ToWorld(cell) + new Vector3(dx * MapSpace.TileSize / 2, 0, dy * MapSpace.TileSize / 2);
                at.Y = MapSpace.GroundY(Map, cell.Level, at.X, at.Z) + Lift;
                yield return new Transform3D(MapSpace.OnSlope(Map, cell).ScaledLocal(along), at);
            }
        }
    }

    /// <summary>A flat plate on every cell, <paramref name="size"/> of a tile wide.</summary>
    private void Plates(Boxes boxes, HashSet<MapPosition> cells, float size)
    {
        var plate = new Vector3(size * MapSpace.TileSize, 0.02f, size * MapSpace.TileSize);
        boxes.Show(cells.Select(c => new Transform3D(MapSpace.OnSlope(Map, c).ScaledLocal(plate), MapSpace.ToGround(Map, c) + (MapSpace.GroundNormal(Map, c) * Lift))));
    }

    /// <summary>The unit box of a colour: see-through and unshaded, one material for every batch of that colour.</summary>
    private BoxMesh MeshOf(Color colour)
    {
        if (!_meshes.TryGetValue(colour, out var mesh))
        {
            _meshes[colour] = mesh = new BoxMesh
            {
                Size = Vector3.One,
                Material = new StandardMaterial3D
                {
                    AlbedoColor = colour,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            };
        }

        return mesh;
    }

    /// <summary>
    /// A unit box at every transform, all in one draw call: one <see cref="MultiMesh"/> made once, whose instances are written into a reused
    /// buffer and uploaded whole; hidden while there are none.
    /// </summary>
    private sealed class Boxes
    {
        private const int Stride = 12; // a Transform3D's 12 floats, row by row with the origin last in each

        private readonly MultiMeshInstance3D _node;
        private float[] _buffer = new float[Stride * 16];
        private int _count;

        public Boxes(Node3D parent, BoxMesh mesh)
        {
            _node = new MultiMeshInstance3D
            {
                Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            parent.AddChild(_node);
        }

        public void Show(IEnumerable<Transform3D> transforms)
        {
            var count = 0;
            foreach (var transform in transforms)
            {
                if (_buffer.Length < (count + 1) * Stride)
                {
                    Array.Resize(ref _buffer, _buffer.Length * 2);
                }

                var (basis, origin) = (transform.Basis, transform.Origin);
                var at = count * Stride;
                (_buffer[at], _buffer[at + 1], _buffer[at + 2], _buffer[at + 3]) = (basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X);
                (_buffer[at + 4], _buffer[at + 5], _buffer[at + 6], _buffer[at + 7]) = (basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y);
                (_buffer[at + 8], _buffer[at + 9], _buffer[at + 10], _buffer[at + 11]) = (basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z);
                count++;
            }

            _node.Visible = count > 0;
            if (count == 0)
            {
                return;
            }

            var multimesh = _node.Multimesh;
            if (count != _count)
            {
                multimesh.InstanceCount = count; // exactly the boxes drawn, so the batch's bounds are theirs
                _count = count;
            }

            RenderingServer.MultimeshSetBuffer(multimesh.GetRid(), _buffer.AsSpan(0, count * Stride));
        }
    }
}
