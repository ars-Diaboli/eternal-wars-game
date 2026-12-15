using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Events;
using Godot;
using Orientation = EternalWars.Core.Domain.Objects.Orientation;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Placeholder map objects on one level. With a viewer, objects come from that player's
/// <see cref="ObjectMemory"/> (last known state under refog, ADR-031); without one (editor) from live state. Either way an object is drawn from its
/// <see cref="KnownObject"/> alone, its caption and a monster's figure too, never from the live object (ADR-541).
/// Objects without art are their stand-in models (<see cref="PlaceholderModel"/>), owned mines carry a flag in the owner's colour,
/// monsters show their creature name.
/// </summary>
/// <remarks>
/// The pieces, plates and flags of the level's objects are instances of one <see cref="MultiMesh"/> per shape and square of
/// <see cref="RegionTiles"/> tiles, coloured per instance (ADR-425): a dense map's tens of thousands of scenery boxes are a few draw calls,
/// and the squares out of the camera's view (or a shadow's) are left out whole. A piece is its shape's unit mesh sized by its instance's
/// transform (<see cref="PieceMeshes"/>, ADR-529), so the sizes the looks give their pieces add no batches; a definition's look is worked
/// out once for each way it lies. A batch's instances are written into an array of its own and go up whole, once a frame, when they changed.
/// A new viewer (hot-seat) or other kinds shown draw again only the objects drawn otherwise now; the rest keep their instances and captions
/// (a caption's text is set again if it reads otherwise). A caption no object uses
/// any more is hidden and kept for the next one. Every piece of a placeholder look is a batch instance (ADR-492), and so are the pickups'
/// sparkles and the towns' smoke (<see cref="LastingEffects"/>, ADR-487, ADR-529): only the captions are nodes of their own. Scenery whose row
/// has a model (<see cref="SceneryModels"/>, ADR-429, shared by the levels), and any other object with a model of its own (a resource pile,
/// ADR-437), is drawn as that model, its meshes instances alike, per mesh and square. Things a hero
/// picks up (<see cref="IsCollectable"/>) glow a little (ADR-484): their models' batches carry a warm rim as their material overlay, and a soft
/// round light lies on the ground under each (<c>shaders/pickup_glow.gdshader</c>), a few golden sparkles rising over it (ADR-487). A town's
/// chimneys smoke (ADR-487); an owned object's flag is a banner on a pole flapping in the wind (<c>shaders/banner.gdshader</c>, ADR-489). A
/// caption shows within
/// <see cref="CaptionRange"/> of the camera, and on the object under the pointer (<see cref="MapViewContext.Pointed"/>) from any distance.
/// </remarks>
public partial class MapObjectsView : Node3D
{
    /// <summary>How far from the camera captions show (world units; the camera is 6 to 40 from what it looks at, 16 at first).</summary>
    public const float CaptionRange = 20f;

    /// <summary>The side of the square of tiles whose pieces of one shape share a <see cref="MultiMesh"/>.</summary>
    public const int RegionTiles = 32;

    private const int BucketShift = 3; // squares of 8 tiles

    private const string GlowShaderPath = "res://shared/shaders/pickup_glow.gdshader";

    /// <summary>The glow's place among transparent things: over the roads' strips, under the fog.</summary>
    private const int GlowPriority = -1;

    /// <summary>The side of the round light under a pickup, in tiles.</summary>
    private const float HaloSize = 1.2f;

    /// <summary>The key of the halos' batches (no model's mesh or box size).</summary>
    private static readonly object HaloLook = new();

    /// <summary>The key of the banners' batches.</summary>
    private static readonly object BannerLook = new();

    /// <summary>The keys of the pickups' sparkles' and the chimneys' smoke's batches.</summary>
    private static readonly object SparkleLook = new();
    private static readonly object SmokeLook = new();

    /// <summary>Where a town's chimneys smoke, from the middle of its footprint.</summary>
    private static readonly Vector3[] Chimneys = [new(-0.55f, 1.25f, -0.35f), new(0.6f, 1.05f, 0.1f)];

    private const string BannerShaderPath = "res://shared/shaders/banner.gdshader";

    /// <summary>The colour of a banner's pole.</summary>
    private static readonly Color PoleColour = new(0.36f, 0.3f, 0.24f);

    private Mesh? _banner;
    private Mesh? _sparkles;
    private Mesh? _smoke;

    private ShaderMaterial? _glow;
    private Mesh? _halo;

    private readonly Dictionary<MapObjectId, KnownObject> _drawn = [];
    private readonly Dictionary<MapObjectId, List<(CellBatch Batch, int Slot)>> _cells = [];
    private readonly Dictionary<MapObjectId, (Label3D Label, string Text)> _captions = [];
    private readonly Stack<Label3D> _spareCaptions = new();
    private readonly HashSet<CellBatch> _changedBatches = [];
    private readonly Callable _upload;
    private bool _uploadPending;
    private readonly Dictionary<MapPosition, MapObjectId> _objectAt = [];
    private readonly Dictionary<MapObjectId, List<MapPosition>> _tilesOf = [];

    /// <summary>The objects with a tile drawn in each square of 8 tiles, to find those a reshape reaches (ADR-533).</summary>
    private readonly Dictionary<(int X, int Y), HashSet<MapObjectId>> _inBucket = [];
    private readonly Dictionary<(object Look, int X, int Y), CellBatch> _batches = [];
    private readonly Dictionary<object, Mesh> _units = [];
    private readonly Dictionary<MapObjectDefinition, Dictionary<Orientation, IReadOnlyList<ModelPart>>> _looks = new(ReferenceEqualityComparer.Instance);
    private readonly ShaderMaterial _pieceMaterial = PieceMeshes.Material();
    private SceneryModels _scenery = null!;
    private MapViewContext _context = null!;
    private int _level;
    private Label3D? _pointedCaption;
    private MapLayer _hiddenObjects;

    public MapObjectsView() => _upload = Callable.From(Upload);

    /// <summary>How many batches the level's scenery and objects are drawn with (for the timing reports, ADR-521).</summary>
    public int BatchCount => _batches.Count;

    /// <summary>How many objects the last <see cref="RebuildAll"/> drew again, and how many it kept as they were (for timing and tests).</summary>
    public (int Redrawn, int Kept) LastRebuild { get; private set; }

    /// <summary>Draws <paramref name="level"/> of <paramref name="context"/>'s map, its models from <paramref name="scenery"/> (one for every level).</summary>
    internal void Bind(MapViewContext context, int level, SceneryModels scenery)
    {
        foreach (var _ in BindInSteps(context, level, scenery, slice: null))
        {
        }
    }

    /// <summary>
    /// <see cref="Bind"/>, drawing <paramref name="slice"/> objects a step (a level drawn while hidden, ADR-533; null: all at once). The view
    /// follows the events from the first step, so an object an edit changes meanwhile is drawn as it is; the last step draws again, as a new
    /// viewer does, whatever no longer matches.
    /// </summary>
    internal IEnumerable<int> BindInSteps(MapViewContext context, int level, SceneryModels scenery, int? slice)
    {
        _context = context;
        _scenery = scenery;
        _level = level;
        _hiddenObjects = context.Hidden & MapLayers.ObjectLayers;
        Follow(context);
        if (slice is { } count)
        {
            var ids = Known().Select(k => k.Id).ToList();
            for (var i = 0; i < ids.Count; i++)
            {
                if (!_drawn.ContainsKey(ids[i]) && Find(ids[i]) is { } known)
                {
                    Add(known);
                }

                if ((i + 1) % count == 0)
                {
                    yield return i;
                }
            }
        }

        RebuildAll();
    }

    private void Follow(MapViewContext context)
    {
        this.WhileInTree(
            () =>
            {
                context.ViewerChanged += RebuildAll;
                context.HiddenChanged += ShowLayers;
                context.PointedChanged += ShowPointedCaption;
            },
            () =>
            {
                context.ViewerChanged -= RebuildAll;
                context.HiddenChanged -= ShowLayers;
                context.PointedChanged -= ShowPointedCaption;
            });
        var events = context.Events;
        this.SubscribeWhileInTree<KnownObjectsChanged>(events, e =>
        {
            if (e.Player == _context.Viewer)
            {
                if (e.Objects.Count > 1)
                {
                    _scenery.Prefetch(_context.State.Map, e.Objects.Select(Find).OfType<KnownObject>()); // their files read side by side (ADR-531)
                }

                e.Objects.ToList().ForEach(RefreshObject);
            }
        });

        // Live changes matter only without a viewer; with one, memory updates arrive as KnownObjectsChanged.
        this.SubscribeWhileInTree<MapObjectPlaced>(events, e => RebuildLive(e.Object));
        this.SubscribeWhileInTree<MapObjectRemoved>(events, e => RebuildLive(e.Object));
        this.SubscribeWhileInTree<MapObjectMoved>(events, e => RebuildLive(e.Object)); // the editor moved it
        this.SubscribeWhileInTree<MapObjectChanged>(events, e => RebuildLive(e.Object));
        this.SubscribeWhileInTree<ObjectOwnerChanged>(events, e => RebuildLive(e.Object)); // a new flag, of any kind that has one
        // The editor painted the ground: what stands there may now be drawn in another family's model (ADR-429).
        this.SubscribeWhileInTree<TerrainPainted>(events, e => e.Positions
            .Where(p => p.Level == _level)
            .Select(p => _objectAt.TryGetValue(p, out var id) ? id : (MapObjectId?)null)
            .OfType<MapObjectId>()
            .Distinct()
            .ToList()
            .ForEach(Rebuild));
        // The editor reshaped the ground: what stands there is placed again on it (found from the tiles drawn, not every object known).
        this.SubscribeWhileInTree<GroundHeightsChanged>(events, e =>
        {
            if (e.Level == _level)
            {
                var reach = ReliefSurface.Reach(e.Area);
                Reached(reach).ForEach(Rebuild);
            }
        });
    }

    /// <summary>The objects with a tile drawn that <paramref name="reach"/> touches, looked up by square, not searched for among every one drawn.</summary>
    private List<MapObjectId> Reached(CornerArea reach)
    {
        var found = new List<MapObjectId>();
        var seen = new HashSet<MapObjectId>();
        for (var by = Bucket(reach.Top - 1); by <= Bucket(reach.Bottom); by++)
        {
            for (var bx = Bucket(reach.Left - 1); bx <= Bucket(reach.Right); bx++)
            {
                foreach (var id in _inBucket.GetValueOrDefault((bx, by)) ?? [])
                {
                    if (seen.Add(id) && _tilesOf[id].Any(reach.Touches))
                    {
                        found.Add(id);
                    }
                }
            }
        }

        return found;
    }

    private static int Bucket(int tile) => tile >> BucketShift; // rounded down, below 0 too

    private void RebuildLive(MapObjectId id)
    {
        if (_context.Viewer is null)
        {
            RefreshObject(id);
        }
    }

    private void RefreshObject(MapObjectId id)
    {
        if (_drawn.TryGetValue(id, out var drawn) && IsCollectable(drawn.Definition.Kind) && Find(id) is null)
        {
            _context.OnArrival(() =>
            {
                if (IsInsideTree() && _drawn.GetValueOrDefault(id) == drawn)
                {
                    Rebuild(id);
                }
            });
            return;
        }

        Rebuild(id);
    }

    /// <summary>
    /// Every object to draw now (a new viewer, other kinds shown): one drawn as it is known now keeps what it has, its caption's text set again
    /// if it reads otherwise; the others are drawn again, and those no longer known taken away.
    /// </summary>
    private void RebuildAll()
    {
        var (redrawn, kept) = (0, 0);
        var known = new HashSet<MapObjectId>();
        var order = new List<MapObjectId>();
        var redraw = new List<KnownObject>();
        foreach (var one in Known())
        {
            known.Add(one.Id);
            order.Add(one.Id);
            if (_drawn.TryGetValue(one.Id, out var drawn) && drawn.Equals(one))
            {
                SetCaption(one);
                kept++;
            }
            else
            {
                redraw.Add(one);
            }
        }

        if (redraw.Count > 1)
        {
            _scenery.Prefetch(_context.State.Map, redraw); // their files read side by side (ADR-531)
        }

        foreach (var one in redraw)
        {
            Remove(one.Id);
            Add(one);
            redrawn++;
        }

        foreach (var id in _drawn.Keys.Where(id => !known.Contains(id)).ToList())
        {
            Remove(id);
        }

        // A tile two remembered objects share points at the later one, as when every object was drawn again in this order.
        foreach (var id in order)
        {
            foreach (var tile in _tilesOf.GetValueOrDefault(id) ?? [])
            {
                _objectAt[tile] = id;
            }
        }

        LastRebuild = (redrawn, kept);
        ShowPointedCaption();
    }

    private void Rebuild(MapObjectId id)
    {
        Remove(id);
        if (Find(id) is { } known)
        {
            Add(known);
        }

        ShowPointedCaption();
    }

    private void Remove(MapObjectId id)
    {
        _drawn.Remove(id);
        if (_cells.Remove(id, out var cells))
        {
            foreach (var (batch, slot) in cells)
            {
                batch.Remove(slot);
            }
        }

        if (_captions.Remove(id, out var caption))
        {
            Spare(caption.Label);
        }

        foreach (var tile in _tilesOf.Remove(id, out var tiles) ? tiles : [])
        {
            if (_objectAt.GetValueOrDefault(tile) == id)
            {
                _objectAt.Remove(tile);
            }

            if (_inBucket.TryGetValue((Bucket(tile.X), Bucket(tile.Y)), out var bucket))
            {
                bucket.Remove(id);
            }
        }
    }

    /// <summary>The objects drawn on this level: those the viewer knows (all without one), of the kinds not hidden (ADR-262).</summary>
    private IEnumerable<KnownObject> Known() => Drawn(_context).Where(k => k.Position.Level == _level);

    /// <summary>The objects drawn on every level of <paramref name="context"/>'s map (<see cref="Known"/>).</summary>
    internal static IEnumerable<KnownObject> Drawn(MapViewContext context) =>
        (context.Viewer is { } viewer ? context.State.Memory.Of(viewer) : context.State.Objects.Select(KnownObject.Live))
        .Where(k => context.Shows(MapLayers.Of(k.Definition.Kind)));

    /// <summary>One object as <see cref="Known"/> gives it, or null: looked up, not searched for (a dense map has tens of thousands).</summary>
    private KnownObject? Find(MapObjectId id) =>
        (_context.Viewer is { } viewer ? _context.State.Memory.Get(viewer, id) : _context.State.FindObject(id) is { } live ? KnownObject.Live(live) : null)
        is { } known && known.Position.Level == _level && _context.Shows(MapLayers.Of(known.Definition.Kind)) ? known : null;

    /// <summary>Other kinds are hidden: the objects are drawn again only when an object layer is among them.</summary>
    private void ShowLayers()
    {
        var hidden = _context.Hidden & MapLayers.ObjectLayers;
        if (hidden != _hiddenObjects)
        {
            _hiddenObjects = hidden;
            RebuildAll();
        }
    }

    private void Add(KnownObject known)
    {
        var map = _context.State.Map;
        var cells = new List<(CellBatch Batch, int Slot)>();
        var tiles = new List<MapPosition>();
        foreach (var (dx, dy, cell) in known.Footprint.OccupiedCells)
        {
            var tile = known.Position.Offset(dx, dy);
            _objectAt[tile] = known.Id;
            tiles.Add(tile);
            var square = (Bucket(tile.X), Bucket(tile.Y));
            if (!_inBucket.TryGetValue(square, out var bucket))
            {
                _inBucket[square] = bucket = [];
            }

            bucket.Add(known.Id);
        }

        // The model (PlaceholderModel): every piece is one of a batch; a piece on a tile of the footprint stands on that tile's ground, the rest
        // over the ground of the top-left tile.
        var origin = MapSpace.ToGround(map, known.Position);

        // Trees, woods, bushes and the nature obstacles: the catalog's models, each placed, turned and sized on its own (ADR-554).
        var dressed = _scenery.Dress(map, known);
        foreach (var (art, place) in dressed ?? [])
        {
            foreach (var (mesh, part) in art.Parts)
            {
                var look = MeshLook(mesh, art.Material);
                cells.Add(Batch(look, () => mesh, place.Origin, finish: art.Material).Add(place * part, Colors.White));
            }
        }

        var model = dressed is not null ? null
            : known.Definition.Kind == MapObjectKind.Scenery ? _scenery.Find(map, known)
            : _scenery.FindObject(known.Definition); // a pile's model and the like (ADR-437)
        if (model is not null)
        {
            var place = model.Place(map, known);
            var collectable = IsCollectable(known.Definition.Kind);
            foreach (var (mesh, part) in model.Parts)
            {
                var look = MeshLook(mesh, model.Material);
                var batch = Batch(look, () => mesh, place.Origin, collectable ? Glow() : null, model.Material);
                cells.Add(batch.Add(place * part, Colors.White));
            }

            if (collectable)
            {
                var tile = known.VisitPosition();
                var ground = MapSpace.ToGround(map, tile);
                var lift = MapSpace.GroundNormal(map, tile) * 0.03f;
                cells.Add(Batch(HaloLook, Halo, ground).Add(new Transform3D(MapSpace.OnSlope(map, tile), ground + lift), Colors.White));
                var sparkles = ground + new Vector3(0, 0.35f, 0);
                cells.Add(Effect(SparkleLook, () => _sparkles ??= LastingEffects.SparkleMesh(), sparkles).Add(new Transform3D(Basis.Identity, sparkles), Colors.White));
            }
        }

        // A monster whose creature is known stands as that creature's figure, as it was seen (ADR-541); a random one keeps its block until the game
        // draws it.
        var creature = model is null && GuardOf(known) is { } guard
            && _context.State.Creatures.TryGet(guard, out var guardian) ? guardian : null;
        if (creature is not null)
        {
            var ground = MapSpace.ToGround(map, known.VisitPosition());
            var look = MonsterLook(creature);
            var figure = _scenery.FindGuard(creature.Id.Value);
            var turn = figure is null ? MonsterTurn : 0f; // Guard GLBs face +Z.
            var place = new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(turn), 0)).Scaled(Vector3.One * look.Scale), ground + (Vector3.Up * look.Hover));
            if (figure is not null)
            {
                foreach (var (mesh, part) in figure.Parts)
                {
                    cells.Add(Batch(mesh, () => mesh, ground).Add(place * part, Colors.White));
                }
            }
            else
            {
                var colour = PlaceholderFigure.ColourOf(creature.Id.Value);
                foreach (var part in PlaceholderFigure.Of(creature))
                {
                    var (unit, scale) = PieceMeshes.Of(part.Shape, part.Size);
                    var sized = place * part.Transform * new Transform3D(Basis.FromScale(scale), Vector3.Zero);
                    cells.Add(Unit((part.Shape, unit), () => PlaceholderFigure.Mesh(part.Shape, unit), ground).Add(sized, PlaceholderFigure.Colour(part.Paint, colour, Palette.Neutral)));
                }
            }
        }

        foreach (var part in model is not null || creature is not null || dressed is not null ? [] : Looks(known))
        {
            var ground = part.Cell is var (dx, dy)
                ? MapSpace.ToGround(map, known.Position.Offset(dx, dy)) - (new Vector3(dx, 0, dy) * MapSpace.TileSize)
                : origin;
            cells.Add(Piece(part.Shape, part.Size, PlaceholderModel.BasisOf(part), ground + part.Position, part.Color));
        }

        var top = MapSpace.ToGround(map, known.Position) + new Vector3((known.Footprint.Width - 1) / 2f, 0.9f, 0);
        if (known.Definition.Kind is MapObjectKind.Mine or MapObjectKind.Town or MapObjectKind.Dwelling or MapObjectKind.ResourceProvider)
        {
            // The owner's banner on its pole (ADR-489), flapping; the cloth runs from the pole along +X.
            var colour = known.Owner is { } owner ? Palette.ForPlayer(_context.State, owner) : Palette.Neutral;
            cells.Add(Piece(ModelShape.Box, new Vector3(0.03f, 0.55f, 0.03f), Basis.Identity, top + new Vector3(-0.16f, -0.12f, 0), PoleColour));
            cells.Add(Batch(BannerLook, Banner, top).Add(new Transform3D(Basis.Identity, top + new Vector3(0, 0.04f, 0)), colour));
        }

        if (known.Definition.Kind == MapObjectKind.Town)
        {
            // Smoke from its chimneys (ADR-487), over the middle of its footprint.
            var middle = MapSpace.ToGround(map, known.Position) + new Vector3((known.Footprint.Width - 1) / 2f, 0, (known.Footprint.Height - 1) / 2f);
            foreach (var chimney in Chimneys)
            {
                cells.Add(Effect(SmokeLook, () => _smoke ??= LastingEffects.SmokeMesh(), middle + chimney).Add(new Transform3D(Basis.Identity, middle + chimney), Colors.White));
            }
        }

        _cells[known.Id] = cells;
        _tilesOf[known.Id] = tiles;
        _drawn[known.Id] = known;
        SetCaption(known);
    }

    /// <summary>The pieces of <paramref name="known"/>'s placeholder look, made once for each definition and the way it lies (ADR-529).</summary>
    private IReadOnlyList<ModelPart> Looks(KnownObject known)
    {
        if (!_looks.TryGetValue(known.Definition, out var lyings))
        {
            _looks[known.Definition] = lyings = [];
        }

        if (!lyings.TryGetValue(known.Orientation, out var parts))
        {
            lyings[known.Orientation] = parts = PlaceholderModel.Of(known.Definition, known.Footprint);
        }

        return parts;
    }

    /// <summary>A piece of <paramref name="shape"/> and <paramref name="size"/>, turned by <paramref name="basis"/>, at <paramref name="at"/>: its shape's unit mesh, sized by the instance.</summary>
    private (CellBatch Batch, int Slot) Piece(ModelShape shape, Vector3 size, Basis basis, Vector3 at, Color colour)
    {
        var (unit, scale) = PieceMeshes.Of(shape, size);
        return Unit((shape, unit), () => PlaceholderModel.Mesh(shape, unit), at).Add(new Transform3D(basis * Basis.FromScale(scale), at), colour);
    }

    /// <summary>The batch in the square <paramref name="at"/> lies in of the unit mesh <paramref name="look"/> names, the mesh made once for every square.</summary>
    private CellBatch Unit(object look, Func<PrimitiveMesh> mesh, Vector3 at) => Batch(look, () =>
    {
        if (!_units.TryGetValue(look, out var made))
        {
            var unit = mesh();
            unit.Material = _pieceMaterial;
            _units[look] = made = unit;
        }

        return made;
    }, at);

    /// <summary>The batch of a lasting effect's mesh in the square <paramref name="at"/> lies in: it casts no shadow.</summary>
    private CellBatch Effect(object look, Func<Mesh> mesh, Vector3 at)
    {
        var batch = Batch(look, mesh, at);
        batch.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return batch;
    }

    /// <summary>
    /// The object's caption as <see cref="MapCaptions"/> gives it from what is known of it (ADR-541), over its entrance: a caption kept from an object that no longer has one if it
    /// had none, its text set again if it reads otherwise, put away if it has none now.
    /// </summary>
    private void SetCaption(KnownObject known)
    {
        var text = MapCaptions.Of(known, _context.State.Creatures);
        var had = _captions.TryGetValue(known.Id, out var caption);
        if (text is null)
        {
            if (had)
            {
                _captions.Remove(known.Id);
                Spare(caption.Label);
            }

            return;
        }

        if (had)
        {
            if (caption.Text != text)
            {
                caption.Label.Text = text;
                _captions[known.Id] = (caption.Label, text);
            }

            return;
        }

        var position = MapSpace.ToGround(_context.State.Map, known.VisitPosition()) + (Vector3.Up * 0.8f);
        if (_spareCaptions.TryPop(out var label))
        {
            label.Text = text;
            label.Position = position;
            label.Visible = true;
        }
        else
        {
            label = new Label3D
            {
                Text = text,
                Position = position,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                PixelSize = 0.006f,
                Modulate = Colors.White,
                OutlineSize = 8,
                VisibilityRangeEnd = CaptionRange,
                VisibilityRangeEndMargin = 2f,
                VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self,
            };
            AddChild(label);
        }

        _captions[known.Id] = (label, text);
    }

    /// <summary>A caption no object uses: hidden, showing only nearby again, kept for the next object that has one.</summary>
    private void Spare(Label3D label)
    {
        if (label == _pointedCaption)
        {
            label.VisibilityRangeEnd = CaptionRange;
            _pointedCaption = null;
        }

        label.Visible = false;
        _spareCaptions.Push(label);
    }

    /// <summary>The caption of the object under the pointer shows from any distance; the one that was there goes back to showing only nearby.</summary>
    private void ShowPointedCaption()
    {
        var pointed = _context.Pointed is { } tile && tile.Level == _level && _objectAt.TryGetValue(tile, out var id) && _captions.TryGetValue(id, out var caption)
            ? caption.Label
            : null;
        if (pointed == _pointedCaption)
        {
            return;
        }

        if (_pointedCaption is not null && IsInstanceValid(_pointedCaption))
        {
            _pointedCaption.VisibilityRangeEnd = CaptionRange;
        }

        _pointedCaption = pointed;
        if (pointed is not null)
        {
            pointed.VisibilityRangeEnd = 0; // no limit
        }
    }

    private static object MeshLook(Mesh mesh, Material? finish) => finish is null ? mesh : (mesh, finish);

    /// <summary>
    /// The batch of <paramref name="look"/> (a shape's unit, a model's mesh, an effect) in the square of tiles <paramref name="at"/> lies in; one made now
    /// takes <paramref name="overlay"/> as its material overlay (a pickup's model, whose meshes no other object uses).
    /// </summary>
    private CellBatch Batch(object look, Func<Mesh> mesh, Vector3 at, Material? overlay = null, Material? finish = null)
    {
        var side = RegionTiles * MapSpace.TileSize;
        var key = (look, (int)Mathf.Floor((at.X + (MapSpace.TileSize / 2)) / side), (int)Mathf.Floor((at.Z + (MapSpace.TileSize / 2)) / side));
        if (!_batches.TryGetValue(key, out var batch))
        {
            // The square's bounds (a tile past its edges for the boxes' overhang, the level's whole height range and more), so the renderer
            // culls it whole however its instances lie, the freed ones too.
            var floor = -_level * MapSpace.LevelSpacing;
            var corner = new Vector3((key.Item2 * side) - (MapSpace.TileSize * 1.5f), floor - 8f, (key.Item3 * side) - (MapSpace.TileSize * 1.5f));
            var bounds = new Aabb(corner, new Vector3(side + (MapSpace.TileSize * 2), 20f, side + (MapSpace.TileSize * 2)));
            batch = new CellBatch(mesh(), bounds, Changed);
            batch.Node.MaterialOverlay = overlay;
            batch.Node.MaterialOverride = finish;
            AddChild(batch.Node);
            _batches[key] = batch;
        }

        return batch;
    }

    /// <summary>A batch's instances changed: it goes up once, at the end of the frame, however many changes it had.</summary>
    private void Changed(CellBatch batch)
    {
        _changedBatches.Add(batch);
        if (!_uploadPending)
        {
            _uploadPending = true;
            _upload.CallDeferred();
        }
    }

    private void Upload()
    {
        _uploadPending = false;
        if (!IsInstanceValid(this))
        {
            return;
        }

        foreach (var batch in _changedBatches)
        {
            batch.Upload();
        }

        _changedBatches.Clear();
    }

    internal static CreatureId? GuardOf(KnownObject known) =>
        known.Definition.Kind == MapObjectKind.Monster && known.Look is { RandomTier: null, Creature: { } guard } ? guard : (CreatureId?)null;

    /// <summary>Where a monster's figure looks: towards the viewer, a little to the right (the figures face +X; −90° is south).</summary>
    private const float MonsterTurn = -125f;

    /// <summary>A monster's figure on its tile: larger for a larger creature, a flyer off the ground.</summary>
    private static (float Scale, float Hover) MonsterLook(Core.Domain.Creatures.CreatureDefinition creature) =>
        (creature.Size switch
        {
            Core.Domain.Creatures.CreatureSize.Large => 1.2f,
            Core.Domain.Creatures.CreatureSize.Medium => 1.05f,
            _ => 0.9f,
        }, creature.IsFlying ? 0.15f : 0);

    /// <summary>
    /// Whether a hero picks the object up, so it glows (ADR-484): resource piles, treasure chests, artifacts, loot and Pandora's Boxes — what
    /// the puzzle map leaves out as gone once visited, monsters, prisons and quest guards aside.
    /// </summary>
    public static bool IsCollectable(MapObjectKind kind) =>
        kind is MapObjectKind.ResourcePile or MapObjectKind.TreasureChest or MapObjectKind.Artifact or MapObjectKind.Loot or MapObjectKind.PandorasBox;

    /// <summary>A banner's cloth: a strip from the pole along +X, finely cut along its length so it can ripple; made once.</summary>
    private Mesh Banner()
    {
        if (_banner is null)
        {
            var material = new ShaderMaterial { Shader = GD.Load<Shader>(BannerShaderPath) };
            _banner = new QuadMesh { Size = new Vector2(0.32f, 0.2f), SubdivideWidth = 8, CenterOffset = new Vector3(0, 0, 0), Material = material };
        }

        return _banner;
    }

    /// <summary>The rim on a pickup's model, made once.</summary>
    private ShaderMaterial Glow()
    {
        if (_glow is null)
        {
            _glow = new ShaderMaterial { Shader = GD.Load<Shader>(GlowShaderPath), RenderPriority = GlowPriority };
            _glow.SetShaderParameter("strength", 0.8f);
        }

        return _glow;
    }

    /// <summary>The round light under a pickup: a flat square on the ground, made once.</summary>
    private Mesh Halo()
    {
        if (_halo is null)
        {
            var material = new ShaderMaterial { Shader = GD.Load<Shader>(GlowShaderPath), RenderPriority = GlowPriority };
            material.SetShaderParameter("halo", true);
            material.SetShaderParameter("strength", 0.55f);
            _halo = new PlaneMesh { Size = new Vector2(HaloSize, HaloSize) * MapSpace.TileSize, Material = material };
        }

        return _halo;
    }
}
