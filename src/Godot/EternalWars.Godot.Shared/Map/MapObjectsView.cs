using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Effects;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Placeholder map objects on one level. With a viewer, objects come from that player's
/// <see cref="ObjectMemory"/> (last known state under refog, ADR-031); without one (editor) from live state.
/// Objects without art are their stand-in models (<see cref="PlaceholderModel"/>), owned mines carry a flag in the owner's colour,
/// monsters show their creature name.
/// </summary>
/// <remarks>
/// The pieces, plates and flags of the level's objects are instances of one <see cref="MultiMesh"/> per shape, size and square of
/// <see cref="RegionTiles"/> tiles, coloured per instance (ADR-425): a dense map's tens of thousands of scenery boxes are a few draw calls,
/// and the squares out of the camera's view (or a shadow's) are left out whole. A batch's instances are written into an array of its own and
/// go up whole, once a frame, when they changed. A new viewer (hot-seat) or other kinds shown draw again only the objects drawn otherwise
/// now; the rest keep their instances, nodes and captions (a caption's text is set again if it reads otherwise). A caption no object uses
/// any more is hidden and kept for the next one. Every piece of a placeholder look is a batch instance (ADR-492); only the captions and the
/// pickups' sparkles and towns' smoke (ADR-487) are nodes of their own, and an object without them has none. Scenery whose row has a model (<see cref="SceneryModels"/>, ADR-429), and any other
/// object with a model of its own (a resource pile, ADR-437), is drawn as that model, its meshes instances alike, per mesh and square. Things a hero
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

    /// <summary>The side of the square of tiles whose boxes of one size share a <see cref="MultiMesh"/>.</summary>
    public const int RegionTiles = 32;

    private const string GlowShaderPath = "res://shared/shaders/pickup_glow.gdshader";

    /// <summary>The glow's place among transparent things: over the roads' strips, under the fog.</summary>
    private const int GlowPriority = -1;

    /// <summary>The side of the round light under a pickup, in tiles.</summary>
    private const float HaloSize = 1.2f;

    /// <summary>The key of the halos' batches (no model's mesh or box size).</summary>
    private static readonly object HaloLook = new();

    /// <summary>The key of the banners' batches.</summary>
    private static readonly object BannerLook = new();

    private const string BannerShaderPath = "res://shared/shaders/banner.gdshader";

    /// <summary>The colour of a banner's pole.</summary>
    private static readonly Color PoleColour = new(0.36f, 0.3f, 0.24f);

    private Mesh? _banner;

    private ShaderMaterial? _glow;
    private Mesh? _halo;

    private readonly Dictionary<MapObjectId, KnownObject> _drawn = [];
    private readonly Dictionary<MapObjectId, Node3D> _nodes = [];
    private readonly Dictionary<MapObjectId, List<(CellBatch Batch, int Slot)>> _cells = [];
    private readonly Dictionary<MapObjectId, (Label3D Label, string Text)> _captions = [];
    private readonly Stack<Label3D> _spareCaptions = new();
    private readonly HashSet<CellBatch> _changedBatches = [];
    private readonly Callable _upload;
    private bool _uploadPending;
    private readonly Dictionary<MapPosition, MapObjectId> _objectAt = [];
    private readonly Dictionary<MapObjectId, List<MapPosition>> _tilesOf = [];
    private readonly Dictionary<(object Look, int X, int Y), CellBatch> _batches = [];
    private readonly SceneryModels _scenery = new();
    private readonly StandardMaterial3D _cellMaterial = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true };
    private MapViewContext _context = null!;
    private int _level;
    private Label3D? _pointedCaption;
    private MapLayer _hiddenObjects;

    public MapObjectsView() => _upload = Callable.From(Upload);

    /// <summary>How many batches the level's scenery and objects are drawn with (for the timing reports, ADR-521).</summary>
    public int BatchCount => _batches.Count;

    /// <summary>How many objects the last <see cref="RebuildAll"/> drew again, and how many it kept as they were (for timing and tests).</summary>
    public (int Redrawn, int Kept) LastRebuild { get; private set; }

    public void Bind(MapViewContext context, int level)
    {
        _context = context;
        _level = level;
        _hiddenObjects = context.Hidden & MapLayers.ObjectLayers;
        RebuildAll();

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
                e.Objects.ToList().ForEach(Rebuild);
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
                _tilesOf.Where(t => t.Value.Any(reach.Touches)).Select(t => t.Key).ToList().ForEach(Rebuild);
            }
        });
    }

    private void RebuildLive(MapObjectId id)
    {
        if (_context.Viewer is null)
        {
            Rebuild(id);
        }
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
                Remove(one.Id);
                Add(one);
                redrawn++;
            }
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
        if (_nodes.Remove(id, out var old))
        {
            old.QueueFree();
        }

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
        }
    }

    /// <summary>The objects drawn on this level: those the viewer knows (all without one), of the kinds not hidden (ADR-262).</summary>
    private IEnumerable<KnownObject> Known() =>
        (_context.Viewer is { } viewer ? _context.State.Memory.Of(viewer) : _context.State.Objects.Select(KnownObject.Of))
        .Where(k => k.Position.Level == _level && _context.Shows(MapLayers.Of(k.Definition.Kind)));

    /// <summary>One object as <see cref="Known"/> gives it, or null: looked up, not searched for (a dense map has tens of thousands).</summary>
    private KnownObject? Find(MapObjectId id) =>
        (_context.Viewer is { } viewer ? _context.State.Memory.Get(viewer, id) : _context.State.FindObject(id) is { } live ? KnownObject.Of(live) : null)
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
        void Cell(Vector3 size, Vector3 position, Color tint) => cells.Add(Box(size, position).Add(new Transform3D(Basis.Identity, position), tint));
        foreach (var (dx, dy, cell) in known.Footprint.OccupiedCells)
        {
            var tile = known.Position.Offset(dx, dy);
            _objectAt[tile] = known.Id;
            tiles.Add(tile);
        }

        // The model (PlaceholderModel): every piece is one of a batch; a piece on a tile of the footprint stands on that tile's ground, the rest
        // over the ground of the top-left tile.
        Node3D? node = null;
        Node3D Root() => node ??= new Node3D { Name = $"Object_{known.Id.Value}" }; // made only for an object with parts of its own
        var origin = MapSpace.ToGround(map, known.Position);
        var model = known.Definition.Kind == MapObjectKind.Scenery
            ? _scenery.Find(known.Definition, SceneryFamilies.Of(map, known.Position, known.Footprint))
            : _scenery.FindObject(known.Definition); // a pile's model and the like (ADR-437)
        if (model is not null)
        {
            var place = model.Place(map, known);
            var collectable = IsCollectable(known.Definition.Kind);
            foreach (var (mesh, part) in model.Parts)
            {
                cells.Add(Batch(mesh, () => mesh, place.Origin, collectable ? Glow() : null).Add(place * part, Colors.White));
            }

            if (collectable)
            {
                var tile = known.VisitPosition();
                var ground = MapSpace.ToGround(map, tile);
                var lift = MapSpace.GroundNormal(map, tile) * 0.03f;
                cells.Add(Batch(HaloLook, Halo, ground).Add(new Transform3D(MapSpace.OnSlope(map, tile), ground + lift), Colors.White));
                var sparkles = Vfx.Sparkles();
                sparkles.Position = ground + new Vector3(0, 0.35f, 0);
                Root().AddChild(sparkles);
            }
        }

        // A monster whose creature is known stands as that creature's figure (a random one keeps its block until the game draws it).
        var creature = model is null && _context.State.FindObject(known.Id) is MonsterGuard { RandomTier: null } guard
            && _context.State.Creatures.TryGet(guard.Creature, out var guardian) ? guardian : null;
        if (creature is not null)
        {
            var ground = MapSpace.ToGround(map, known.VisitPosition());
            var look = MonsterLook(creature);
            var place = new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(MonsterTurn), 0)).Scaled(Vector3.One * look.Scale), ground + (Vector3.Up * look.Hover));
            var colour = PlaceholderFigure.ColourOf(creature.Id.Value);
            foreach (var part in PlaceholderFigure.Of(creature))
            {
                var key = (part.Shape, part.Size);
                cells.Add(Batch(key, () => FigureMesh(part.Shape, part.Size), ground).Add(place * part.Transform, PlaceholderFigure.Colour(part.Paint, colour, Palette.Neutral)));
            }
        }

        foreach (var part in model is not null || creature is not null ? [] : PlaceholderModel.Of(known.Definition, known.Footprint))
        {
            var ground = part.Cell is var (dx, dy)
                ? MapSpace.ToGround(map, known.Position.Offset(dx, dy)) - (new Vector3(dx, 0, dy) * MapSpace.TileSize)
                : origin;
            var at = ground + part.Position;
            cells.Add(Batch((part.Shape, part.Size), () => PieceMesh(part.Shape, part.Size), at).Add(new Transform3D(PlaceholderModel.BasisOf(part), at), part.Color));
        }

        var top = MapSpace.ToGround(map, known.Position) + new Vector3((known.Footprint.Width - 1) / 2f, 0.9f, 0);
        if (known.Definition.Kind is MapObjectKind.Mine or MapObjectKind.Town or MapObjectKind.Dwelling or MapObjectKind.ResourceProvider)
        {
            // The owner's banner on its pole (ADR-489), flapping; the cloth runs from the pole along +X.
            var colour = known.Owner is { } owner ? Palette.ForPlayer(_context.State, owner) : Palette.Neutral;
            Cell(new Vector3(0.03f, 0.55f, 0.03f), top + new Vector3(-0.16f, -0.12f, 0), PoleColour);
            cells.Add(Batch(BannerLook, Banner, top).Add(new Transform3D(Basis.Identity, top + new Vector3(0, 0.04f, 0)), colour));
        }

        if (known.Definition.Kind == MapObjectKind.Town)
        {
            // Smoke from its chimneys (ADR-487), over the middle of its footprint.
            var middle = MapSpace.ToGround(map, known.Position) + new Vector3((known.Footprint.Width - 1) / 2f, 0, (known.Footprint.Height - 1) / 2f);
            foreach (var chimney in new[] { new Vector3(-0.55f, 1.25f, -0.35f), new Vector3(0.6f, 1.05f, 0.1f) })
            {
                var smoke = Vfx.Smoke();
                smoke.Position = middle + chimney;
                Root().AddChild(smoke);
            }
        }

        _cells[known.Id] = cells;
        _tilesOf[known.Id] = tiles;
        _drawn[known.Id] = known;
        SetCaption(known);
        if (node is not null)
        {
            AddChild(node);
            _nodes[known.Id] = node;
        }
    }

    /// <summary>
    /// The object's caption as <see cref="Caption"/> reads it now, over its entrance: a caption kept from an object that no longer has one if it
    /// had none, its text set again if it reads otherwise, put away if it has none now.
    /// </summary>
    private void SetCaption(KnownObject known)
    {
        var text = Caption(known);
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

    /// <summary>The batch of boxes of <paramref name="size"/> in the square of tiles <paramref name="at"/> lies in.</summary>
    private CellBatch Box(Vector3 size, Vector3 at) => Batch(size, () => new BoxMesh { Size = size, Material = _cellMaterial }, at);

    /// <summary>
    /// The batch of <paramref name="look"/> (a box's size or a model's mesh) in the square of tiles <paramref name="at"/> lies in; one made now
    /// takes <paramref name="overlay"/> as its material overlay (a pickup's model, whose meshes no other object uses).
    /// </summary>
    private CellBatch Batch(object look, Func<Mesh> mesh, Vector3 at, Material? overlay = null)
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

    /// <summary>Monsters show their creature (and, in the editor, the count), towns, dwellings and buildings their name; pickups stay unlabelled.</summary>
    private string? Caption(KnownObject known) => _context.State.FindObject(known.Id) switch
    {
        MonsterGuard { RandomTier: { } tier } monster => (tier == 0 ? "Random monster" : $"Random monster, tier {tier}") + (monster.Count is { } n ? $" ×{n}" : ""),
        MonsterGuard monster => _context.Viewer is null && monster.Count is { } count ? $"{CreatureName(monster)} ×{count}" : CreatureName(monster),
        Core.Domain.Towns.Town { IsRandom: true } town => $"{town.Name} (random town)",
        Core.Domain.Towns.Town town => town.Name,
        CreatureDwelling dwelling => _context.State.Creatures.TryGet(dwelling.Creature, out var dwelt) ? $"{dwelt.Name} dwelling" : dwelling.Creature.Value,
        Marketplace => "Marketplace",
        ResourceProvider provider => provider.Definition.Name,
        LootSite { Vanishes: false } site => site.Definition.Name,
        BuffSite or TrainingSite or Observatory or HillFort or TownGate or WarMachineFactory or Prison or CreatureBank or DenOfThieves or AstrologersTower or Sanctuary
            or Cartographer or ArtifactMerchant or RefugeeCamp or SacrificialAltar or Sphinx or WitchHut or Shrine or SkillSchool or Obelisk or CombatPlace or PandorasBox or QuestSite
            or Deposit or MagiWindow or MagiEye or KeymasterTent or BorderPost or MapTavern or MapGarrison => _context.State.FindObject(known.Id)!.Definition.Name,
        _ => null,
    };

    private string CreatureName(MonsterGuard monster) =>
        _context.State.Creatures.TryGet(monster.Creature, out var creature) ? creature.Name : monster.Creature.Value;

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

    /// <summary>A figure piece's mesh for its batch, coloured by each instance.</summary>
    private Mesh FigureMesh(FigureShape shape, Vector3 size)
    {
        var mesh = PlaceholderFigure.Mesh(shape, size);
        mesh.Material = _cellMaterial;
        return mesh;
    }

    /// <summary>A placeholder model's piece mesh for its batch, coloured by each instance.</summary>
    private Mesh PieceMesh(ModelShape shape, Vector3 size)
    {
        var mesh = PlaceholderModel.Mesh(shape, size);
        mesh.Material = _cellMaterial;
        return mesh;
    }
}

/// <summary>
/// Boxes of one size (or one scenery model's mesh) as instances of one <see cref="MultiMesh"/>, each with its place and colour, within fixed bounds the renderer culls by.
/// A freed instance is hidden (scaled to nothing) and given to the next box. The instances are written into an array (a transform's 12 floats
/// and the colour's 4 each) and go up whole in one call (<see cref="Upload"/>); when they are all taken the instances are doubled.
/// </summary>
internal sealed class CellBatch
{
    private const int Stride = 16; // a Transform3D's 12 floats, row by row with the origin last in each, then the colour's 4

    private readonly MultiMesh _multi;
    private readonly Action<CellBatch> _changed;
    private readonly Stack<int> _free = new();
    private float[] _buffer = new float[64 * Stride];
    private int _count;
    private bool _dirty;

    /// <param name="changed">Told when the instances first change after an upload.</param>
    public CellBatch(Mesh mesh, Aabb bounds, Action<CellBatch> changed)
    {
        _multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, CustomAabb = bounds };
        Node = new MultiMeshInstance3D { Multimesh = _multi, Name = "Cells" };
        _changed = changed;
    }

    public MultiMeshInstance3D Node { get; }

    public (CellBatch Batch, int Slot) Add(Transform3D place, Color color)
    {
        if (!_free.TryPop(out var slot))
        {
            slot = _count++;
            if (_buffer.Length < _count * Stride)
            {
                Array.Resize(ref _buffer, _buffer.Length * 2);
            }
        }

        var at = _buffer.AsSpan(slot * Stride, Stride);
        var (basis, origin) = (place.Basis, place.Origin);
        (at[0], at[1], at[2], at[3]) = (basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X);
        (at[4], at[5], at[6], at[7]) = (basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y);
        (at[8], at[9], at[10], at[11]) = (basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z);
        (at[12], at[13], at[14], at[15]) = (color.R, color.G, color.B, color.A);
        Change();
        return (this, slot);
    }

    /// <summary>The instance is hidden: all zeros, a transform that scales to nothing.</summary>
    public void Remove(int slot)
    {
        _buffer.AsSpan(slot * Stride, Stride).Clear();
        _free.Push(slot);
        Change();
    }

    /// <summary>The instances as written, in one call; the instance count doubles (from 64) when they no longer fit.</summary>
    public void Upload()
    {
        _dirty = false;
        if (_count > _multi.InstanceCount)
        {
            var instances = Math.Max(64, _multi.InstanceCount);
            while (instances < _count)
            {
                instances *= 2;
            }

            _multi.InstanceCount = instances;
        }

        var size = _multi.InstanceCount * Stride;
        if (_buffer.Length < size)
        {
            Array.Resize(ref _buffer, size);
        }

        RenderingServer.MultimeshSetBuffer(_multi.GetRid(), _buffer.AsSpan(0, size));
        _multi.VisibleInstanceCount = _count;
    }

    private void Change()
    {
        if (!_dirty)
        {
            _dirty = true;
            _changed(this);
        }
    }
}

internal static class KnownObjectExtensions
{
    public static MapPosition VisitPosition(this KnownObject known) =>
        known.Position.Offset(known.Footprint.VisitOffset.Dx, known.Footprint.VisitOffset.Dy);
}
