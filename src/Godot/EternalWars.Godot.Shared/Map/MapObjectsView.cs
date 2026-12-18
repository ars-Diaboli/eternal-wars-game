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
/// ADR-437), is drawn as that model, its meshes instances alike, per mesh and square. Artifacts carry a tier-specific rim and glints (ADR-587). A town's
/// chimneys smoke (ADR-487); an owned object's flag is a banner on a pole flapping in the wind (<c>shaders/banner.gdshader</c>, ADR-489). A
/// caption, when enabled and its entrance explored, shows within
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

    private readonly Dictionary<Color, ShaderMaterial> _glows = [];
    private Mesh? _contact;

    private readonly Dictionary<MapObjectId, KnownObject> _drawn = [];
    private readonly Dictionary<MapObjectId, List<(CellBatch Batch, int Slot)>> _cells = [];
    private readonly Dictionary<MapObjectId, (Label3D Label, string Text)> _captions = [];
    private readonly Stack<Label3D> _spareCaptions = new();
    private readonly HashSet<CellBatch> _changedBatches = [];
    private readonly Callable _upload;
    private bool _uploadPending;
    private readonly DrawnObjectTiles _objectsAt = new();
    internal ObjectGround? Ground { get; init; }

    internal Texture2D? FogMask { get; init; }
    private readonly Dictionary<Mesh, Mesh> _siteMeshes = [];
    private readonly Dictionary<MapObjectId, List<MapPosition>> _tilesOf = [];

    /// <summary>The objects with a tile drawn in each square of 8 tiles, to find those a reshape reaches (ADR-533).</summary>
    private readonly Dictionary<(int X, int Y), HashSet<MapObjectId>> _inBucket = [];
    private readonly Dictionary<(object Look, int X, int Y), CellBatch> _batches = [];
    private readonly Dictionary<object, Mesh> _units = [];
    private readonly Dictionary<MapObjectDefinition, Dictionary<Orientation, IReadOnlyList<ModelPart>>> _looks = new(ReferenceEqualityComparer.Instance);
    private readonly ShaderMaterial _pieceMaterial = PieceMeshes.Material();
    private readonly ShaderMaterial _winterPieces = PieceMeshes.Material(snow: true);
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
                context.ViewerChanged += RefreshYards;
                context.HiddenChanged += ShowLayers;
                context.HiddenChanged += RefreshYards;
                context.PointedChanged += ShowPointedCaption;
                context.ObjectLabelsChanged += RefreshCaptions;
                ArtifactColours.Changed += RefreshArtifacts;
            },
            () =>
            {
                context.ViewerChanged -= RebuildAll;
                context.ViewerChanged -= RefreshYards;
                context.HiddenChanged -= ShowLayers;
                context.HiddenChanged -= RefreshYards;
                context.PointedChanged -= ShowPointedCaption;
                context.ObjectLabelsChanged -= RefreshCaptions;
                ArtifactColours.Changed -= RefreshArtifacts;
            });
        var events = context.Events;
        this.SubscribeWhileInTree<TilesRevealed>(events, EntrancesRevealed);
        FollowYards(events);
        FollowWoods(events);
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
        // A new family can change both the model (ADR-429) and the slope under nearby feet.
        this.SubscribeWhileInTree<TerrainPainted>(events, e =>
        {
            var area = ReliefSurface.ReachOfPaint(e.Positions.Where(p => p.Level == _level));
            if (!area.IsEmpty)
            {
                Reached(area).ForEach(Rebuild);
            }
        });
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
                if (IsWood(one))
                {
                    RefreshBank(one.Id);
                }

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
                _objectsAt.Add(tile, _drawn[id]);
            }
        }

        LastRebuild = (redrawn, kept);
        ShowPointedCaption();
    }

    private void RefreshArtifacts()
    {
        foreach (var id in _drawn.Values.Where(o => o.Definition.ArtifactTier.HasValue).Select(o => o.Id).ToArray())
        {
            Rebuild(id);
        }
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
        _drawn.Remove(id, out var previous);
        var wood = previous is not null && IsWood(previous);
        _newWoods.Remove(id);
        RemoveYard(id);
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
            _objectsAt.Remove(tile, id);
            if (wood)
            {
                _canopy.Remove(tile, id);
                _banks.Remove(tile);
            }
            Ground?.Mark(tile);
            MarkYard(tile);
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
        ShowRiverBanks();
        var hidden = _context.Hidden & MapLayers.ObjectLayers;
        if (hidden != _hiddenObjects)
        {
            _hiddenObjects = hidden;
            RebuildAll();
        }
    }

    private void AddModel(KnownObject known, SceneryModel model, List<(CellBatch Batch, int Slot)> cells, bool isScenery)
    {
        var map = _context.State.Map;
        var tier = known.Definition.ArtifactTier;
        var place = model.Place(map, known);
        RegisterDoor(known, place);
        if (isScenery)
        {
            place = SceneryFit.Mountain(map, known, model, place);
        }

        var light = tier is { } quality ? Palette.ArtifactLight(_context.State.Artifacts, known.Look, quality) : Colors.White;
        foreach (var (source, part) in model.Parts)
        {
            var transform = place * part;
            var mesh = isScenery ? _scenery.ForInstance(source, transform) : source;
            if (MapObjectKinds.Get(known.Definition.Kind).Entrance == MapObjectKinds.EntranceRole.ResourceSite)
            {
                mesh = SiteMesh(mesh);
            }

            var look = MeshLook(mesh, model.Material);
            var sculpted = tier.HasValue && mesh.SurfaceGetMaterial(0) is ShaderMaterial;
            var glow = tier.HasValue && !sculpted ? Glow(light) : null;
            // A set piece can share its fallback mesh with a regular artifact of the same tier.
            if (glow is not null)
            {
                look = (look, glow);
            }

            var batch = Batch(look, () => mesh, place.Origin, glow, model.Material, fit: isScenery);
            cells.Add(batch.Add(transform, sculpted ? light : Colors.White));
        }

        if (tier.HasValue)
        {
            var tile = known.VisitPosition();
            cells.Add(Contact(tile, 0.66f * SceneryModel.ArtifactScale));
            var sparkles = place * model.Bounds.GetCenter();
            // The light volume needs the height above its tile, including the model's hover.
            var glowData = light with { A = sparkles.Y - MapSpace.ToGround(map, tile).Y };
            cells.Add(Effect(SparkleLook, () => _sparkles ??= LastingEffects.SparkleMesh(), sparkles)
                .Add(new Transform3D(Basis.FromScale(Vector3.One * SceneryModel.ArtifactScale), sparkles), glowData));
        }
    }

    // Soft contact under feet and roots, including when Low drops the sun shadow.
    private (CellBatch Batch, int Slot) Contact(MapPosition tile, float width)
    {
        _contact ??= new PlaneMesh
        {
            Size = Vector2.One,
            Material = new StandardMaterial3D
            {
                AlbedoTexture = Effects.Vfx.RoundTexture(0.25f),
                AlbedoColor = new Color(0.025f, 0.016f, 0.01f, 0.65f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                RenderPriority = GlowPriority,
            },
        };
        var map = _context.State.Map;
        var at = MapSpace.ToGround(map, tile) + (MapSpace.GroundNormal(map, tile) * 0.025f);
        var basis = MapSpace.OnSlope(map, tile) * Basis.FromScale(new Vector3(width, 1, width * 0.8f));
        return Effect(_contact, () => _contact, at).Add(new Transform3D(basis, at), Colors.White);
    }

    private void AddBanner(KnownObject known, SceneryModel? model, Vector3 origin, List<(CellBatch Batch, int Slot)> cells)
    {
        var top = origin + new Vector3((known.Footprint.Width - 1) / 2f, 0.9f, 0);
        var length = 0.55f;
        if (model is not null)
        {
            // Keep the flag above the roof and the mast planted even in an open shaft yard.
            (top, length) = model.Banner(_context.State.Map, known, top);
        }

        // The owner's banner on its pole (ADR-489), flapping. The cloth runs from the pole along +X.
        var colour = known.Owner is { } owner ? Palette.ForPlayer(_context.State, owner) : Palette.Neutral;
        var pole = top + new Vector3(-0.16f, 0.155f - (length / 2), 0);
        cells.Add(Piece(ModelShape.Box, new Vector3(0.03f, length, 0.03f), Basis.Identity, pole, PoleColour));
        var scale = known.Definition.Town.HasValue ? 1.65f : 1f;
        var cloth = new Transform3D(Basis.FromScale(Vector3.One * scale), top + new Vector3(0.16f * (scale - 1), 0.04f, 0));
        cells.Add(Batch(BannerLook, Banner, top).Add(cloth, colour));
    }

    private void Add(KnownObject known)
    {
        var map = _context.State.Map;
        var cells = new List<(CellBatch Batch, int Slot)>();
        var tiles = new List<MapPosition>();
        foreach (var (dx, dy, cell) in known.Footprint.OccupiedCells)
        {
            var tile = known.Position.Offset(dx, dy);
            _objectsAt.Add(tile, known);
            Ground?.Mark(tile);
            MarkYard(tile);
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
        if (dressed is not null)
        {
            if (IsWood(known))
            {
                foreach (var tile in tiles)
                {
                    _canopy.Plant(tile, known.Id);
                }

                _newWoods[known.Id] = dressed;
                QueueUpload();
            }
            else
            {
                AddDressedArt(known, dressed, cells);
            }
        }

        var isScenery = known.Definition.Kind == MapObjectKind.Scenery;
        if (isScenery)
        {
            AddBedrock(known, cells);
        }

        var snow = dressed is null && SnowCover.Applies(map, known.Definition, known.Position, known.Footprint);
        var model = dressed is not null ? null
            : isScenery ? _scenery.Find(map, known)
            : _scenery.FindObject(known); // a pile's model and the like (ADR-437)
        if (model is not null)
        {
            AddModel(known, snow ? _scenery.SnowCovered(model) : model, cells, isScenery);
        }

        // A monster whose creature is known stands as that creature's figure, as it was seen (ADR-541); a random one keeps its block until the game
        // draws it.
        var creature = model is null && GuardOf(known) is { } guard
            && _context.State.Creatures.TryGet(guard, out var guardian) ? guardian : null;
        if (creature is not null)
        {
            var ground = MapSpace.ToGround(map, known.VisitPosition());
            var look = MonsterLook(creature);
            cells.Add(Contact(known.VisitPosition(), 0.76f * look.Scale));
            var figure = _scenery.FindGuard(creature.Id.Value);
            var turn = figure is null ? MonsterTurn : 0f; // Guard GLBs face +Z.
            // Recover half the height shortfall so small guards still look small beside a rider.
            var figureScale = look.Scale;
            if (figure is not null)
            {
                var target = Mathf.Clamp(1.04f / Math.Max(0.01f, figure.Bounds.Size.Y), look.Scale, 1.36f);
                figureScale = Mathf.Lerp(look.Scale, target, 0.5f);
            }
            var place = new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(turn), 0)).Scaled(Vector3.One * figureScale), ground + (Vector3.Up * look.Hover));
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
            cells.Add(Piece(part.Shape, part.Size, PlaceholderModel.BasisOf(part), ground + part.Position, part.Color, snow));
        }

        if (known.Definition.Kind is MapObjectKind.Mine or MapObjectKind.Town or MapObjectKind.Dwelling or MapObjectKind.ResourceProvider)
        {
            AddBanner(known, model, origin, cells);
        }

        if (known.Definition.Kind == MapObjectKind.Town)
        {
            AddSmoke(known, model, origin, cells);
        }

        AddCollectableEffects(known, cells);
        _cells[known.Id] = cells;
        _tilesOf[known.Id] = tiles;
        _drawn[known.Id] = known;
        SetCaption(known);
    }

    // The catalog is shared across levels. Only the surfaces with airborne effects need
    // level-specific materials, and all instances of a site on this level share the copy.
    private Mesh SiteMesh(Mesh source)
    {
        if (!_siteMeshes.TryGetValue(source, out var mesh))
        {
            mesh = LastingEffects.WithFogMask(source, FogMask);
            _siteMeshes.Add(source, mesh);
        }

        return mesh;
    }

    private void AddSmoke(KnownObject known, SceneryModel? model, Vector3 origin, List<(CellBatch Batch, int Slot)> cells)
    {
        var middle = origin + new Vector3((known.Footprint.Width - 1) / 2f, 0, (known.Footprint.Height - 1) / 2f);
        var place = model?.Place(_context.State.Map, known) ?? new Transform3D(Basis.Identity, middle);
        foreach (var chimney in Chimneys)
        {
            var source = place * chimney;
            cells.Add(Effect(SmokeLook, () => _smoke ??= LastingEffects.SmokeMesh(FogMask), source).Add(new Transform3D(Basis.Identity, source), Colors.White));
        }
    }

    private void AddArt(SceneryModel art, Transform3D place, Color tint, List<(CellBatch Batch, int Slot)> cells)
    {
        foreach (var (source, part) in art.Parts)
        {
            var transform = place * part;
            var mesh = _scenery.ForInstance(source, transform);
            var look = MeshLook(mesh, art.Material);
            cells.Add(Batch(look, () => mesh, place.Origin, finish: art.Material, fit: true).Add(transform, tint));
        }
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
    private (CellBatch Batch, int Slot) Piece(ModelShape shape, Vector3 size, Basis basis, Vector3 at, Color colour, bool snow = false)
    {
        var (unit, scale) = PieceMeshes.Of(shape, size);
        return Unit((shape, unit, snow), () => PlaceholderModel.Mesh(shape, unit), at, snow).Add(new Transform3D(basis * Basis.FromScale(scale), at), colour);
    }

    /// <summary>The batch in the square <paramref name="at"/> lies in of the unit mesh <paramref name="look"/> names, the mesh made once for every square.</summary>
    private CellBatch Unit(object look, Func<PrimitiveMesh> mesh, Vector3 at, bool snow = false) => Batch(look, () =>
    {
        if (!_units.TryGetValue(look, out var made))
        {
            var unit = mesh();
            unit.Material = snow ? _winterPieces : _pieceMaterial;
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

    private static object MeshLook(Mesh mesh, Material? finish) => finish is null ? mesh : (mesh, finish);

    /// <summary>
    /// The batch of <paramref name="look"/> (a shape's unit, a model's mesh, an effect) in the square of tiles <paramref name="at"/> lies in; one made now
    /// takes <paramref name="overlay"/> as its material overlay (a pickup's model, whose meshes no other object uses).
    /// </summary>
    private CellBatch Batch(object look, Func<Mesh> mesh, Vector3 at, Material? overlay = null, Material? finish = null, bool fit = false)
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
            batch = new CellBatch(mesh(), fit ? null : bounds, Changed);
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
        QueueUpload();
    }

    private void QueueUpload()
    {
        if (!_uploadPending)
        {
            _uploadPending = true;
            _upload.CallDeferred();
        }
    }

    private void Upload()
    {
        if (!IsInstanceValid(this))
        {
            return;
        }

        DrawWoods();
        DrawYards();
        Ground?.Upload(_context.State.Map, _objectsAt, _drawn);
        _uploadPending = false;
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
    /// Whether a hero picks the object up: resource piles, treasure chests, artifacts, loot and Pandora's Boxes — what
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

    private ShaderMaterial Glow(Color accent)
    {
        if (!_glows.TryGetValue(accent, out var glow))
        {
            glow = new ShaderMaterial { Shader = GD.Load<Shader>(GlowShaderPath), RenderPriority = GlowPriority };
            glow.SetShaderParameter("accent", accent);
            _glows.Add(accent, glow);
        }

        return glow;
    }
}
