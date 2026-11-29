using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Placeholder map objects on one level. With a viewer, objects come from that player's
/// <see cref="ObjectMemory"/> (last known state under refog, ADR-031); without one (editor) from live state.
/// Blocked cells are boxes, the entrance a flat plate, owned mines carry a flag in the owner's colour,
/// monsters show their creature name.
/// </summary>
/// <remarks>
/// The boxes, plates and flags of the level's objects are instances of one <see cref="MultiMesh"/> per size and square of
/// <see cref="RegionTiles"/> tiles, coloured per instance (ADR-425): a dense map's tens of thousands of scenery boxes are a few draw calls,
/// and the squares out of the camera's view (or a shadow's) are left out whole. Only the quest objects' shapes and the captions are nodes of
/// their own, and an object without them has none. Scenery whose row has a model (<see cref="SceneryModels"/>, ADR-429), and any other
/// object with a model of its own (a resource pile, ADR-437), is drawn as that model, its meshes instances alike, per mesh and square. A caption shows within
/// <see cref="CaptionRange"/> of the camera, and on the object under the pointer (<see cref="MapViewContext.Pointed"/>) from any distance.
/// </remarks>
public partial class MapObjectsView : Node3D
{
    /// <summary>How far from the camera captions show (world units; the camera is 6 to 40 from what it looks at, 16 at first).</summary>
    public const float CaptionRange = 20f;

    /// <summary>The side of the square of tiles whose boxes of one size share a <see cref="MultiMesh"/>.</summary>
    public const int RegionTiles = 32;

    private readonly Dictionary<MapObjectId, Node3D> _nodes = [];
    private readonly Dictionary<MapObjectId, List<(CellBatch Batch, int Slot)>> _cells = [];
    private readonly Dictionary<MapObjectId, Label3D> _captions = [];
    private readonly Dictionary<MapPosition, MapObjectId> _objectAt = [];
    private readonly Dictionary<MapObjectId, List<MapPosition>> _tilesOf = [];
    private readonly Dictionary<(object Look, int X, int Y), CellBatch> _batches = [];
    private readonly MeshCache _meshes = new();
    private readonly SceneryModels _scenery = new();
    private readonly StandardMaterial3D _cellMaterial = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true };
    private MapViewContext _context = null!;
    private int _level;
    private Label3D? _pointedCaption;
    private MapLayer _hiddenObjects;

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
        this.SubscribeWhileInTree<MineOwnerChanged>(events, e => RebuildLive(e.Mine));
        this.SubscribeWhileInTree<DwellingOwnerChanged>(events, e => RebuildLive(e.Dwelling));
        this.SubscribeWhileInTree<ProviderOwnerChanged>(events, e => RebuildLive(e.Provider));
        this.SubscribeWhileInTree<GarrisonOwnerChanged>(events, e => RebuildLive(e.Garrison));
        this.SubscribeWhileInTree<TownOwnerChanged>(events, e => RebuildLive(e.Town));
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

    private void RebuildAll()
    {
        foreach (var node in _nodes.Values)
        {
            node.QueueFree();
        }

        _nodes.Clear();
        _cells.Clear();
        _captions.Clear();
        _objectAt.Clear();
        _tilesOf.Clear();
        _pointedCaption = null;
        foreach (var batch in _batches.Values)
        {
            batch.Clear();
        }

        foreach (var known in Known())
        {
            Add(known);
        }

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

        if (_captions.Remove(id, out var caption) && caption == _pointedCaption)
        {
            _pointedCaption = null;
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

        // The model (PlaceholderModel): a piece on a tile of the footprint stands on that tile's ground, as one of a batch; the rest
        // are nodes over the ground of the top-left tile.
        Node3D? node = null;
        Node3D Root() => node ??= new Node3D { Name = $"Object_{known.Id.Value}" }; // made only for an object with parts of its own
        var origin = MapSpace.ToGround(map, known.Position);
        var model = known.Definition.Kind == MapObjectKind.Scenery
            ? _scenery.Find(known.Definition, SceneryFamilies.Of(map, known.Position, known.Footprint))
            : _scenery.FindObject(known.Definition); // a pile's model and the like (ADR-437)
        if (model is not null)
        {
            var place = model.Place(map, known);
            foreach (var (mesh, part) in model.Parts)
            {
                cells.Add(Batch(mesh, () => mesh, place.Origin).Add(place * part, Colors.White));
            }
        }

        foreach (var part in model is null ? PlaceholderModel.Of(known.Definition, known.Footprint) : [])
        {
            if (part.Cell is var (dx, dy))
            {
                var offset = new Vector3(dx, 0, dy) * MapSpace.TileSize;
                Cell(part.Size, MapSpace.ToGround(map, known.Position.Offset(dx, dy)) + (part.Position - offset), part.Color);
            }
            else
            {
                Root().AddChild(Shape(part, origin));
            }
        }

        var top = MapSpace.ToGround(map, known.Position) + new Vector3((known.Footprint.Width - 1) / 2f, 0.9f, 0);
        if (known.Definition.Kind is MapObjectKind.Mine or MapObjectKind.Town or MapObjectKind.Dwelling or MapObjectKind.ResourceProvider)
        {
            Cell(new Vector3(0.3f, 0.3f, 0.05f), top, known.Owner is { } owner ? Palette.ForPlayer(_context.State, owner) : Palette.Neutral);
        }

        _cells[known.Id] = cells;
        _tilesOf[known.Id] = tiles;
        if (Caption(known) is { } caption)
        {
            var label = new Label3D
            {
                Text = caption,
                Position = MapSpace.ToGround(map, known.VisitPosition()) + (Vector3.Up * 0.8f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                PixelSize = 0.006f,
                Modulate = Colors.White,
                OutlineSize = 8,
                VisibilityRangeEnd = CaptionRange,
                VisibilityRangeEndMargin = 2f,
                VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self,
            };
            Root().AddChild(label);
            _captions[known.Id] = label;
        }

        if (node is not null)
        {
            AddChild(node);
            _nodes[known.Id] = node;
        }
    }

    /// <summary>The caption of the object under the pointer shows from any distance; the one that was there goes back to showing only nearby.</summary>
    private void ShowPointedCaption()
    {
        var pointed = _context.Pointed is { } tile && tile.Level == _level && _objectAt.TryGetValue(tile, out var id) ? _captions.GetValueOrDefault(id) : null;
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

    /// <summary>The batch of <paramref name="look"/> (a box's size or a model's mesh) in the square of tiles <paramref name="at"/> lies in.</summary>
    private CellBatch Batch(object look, Func<Mesh> mesh, Vector3 at)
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
            batch = new CellBatch(mesh(), bounds);
            AddChild(batch.Node);
            _batches[key] = batch;
        }

        return batch;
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

    /// <summary>A piece of the model that stands on no tile of its own, as a node; objects of one colour and size share mesh and material.</summary>
    private MeshInstance3D Shape(ModelPart part, Vector3 at) => new()
    {
        Mesh = part.Shape switch
        {
            ModelShape.Box => _meshes.Box(part.Size, part.Color),
            ModelShape.Cone => _meshes.Cylinder(0, part.Size.X, part.Size.Y, part.Color),
            ModelShape.Cylinder => _meshes.Cylinder(part.Size.X, part.Size.X, part.Size.Y, part.Color),
            _ => _meshes.Sphere(part.Size.X, part.Color),
        },
        Position = at + part.Position,
    };
}

/// <summary>
/// Boxes of one size (or one scenery model's mesh) as instances of one <see cref="MultiMesh"/>, each with its place and colour, within fixed bounds the renderer culls by.
/// A freed instance is hidden (scaled to nothing) and given to the next box; when they are all taken the instances are doubled and written
/// again (a new count clears them).
/// </summary>
internal sealed class CellBatch
{
    private static readonly Transform3D Hidden = new(Basis.Identity.Scaled(Vector3.Zero), Vector3.Zero);

    private readonly MultiMesh _multi;
    private readonly List<(Transform3D Place, Color Color)> _slots = [];
    private readonly Stack<int> _free = new();

    public CellBatch(Mesh mesh, Aabb bounds)
    {
        _multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, CustomAabb = bounds };
        Node = new MultiMeshInstance3D { Multimesh = _multi, Name = "Cells" };
    }

    public MultiMeshInstance3D Node { get; }

    public (CellBatch Batch, int Slot) Add(Transform3D place, Color color)
    {
        if (!_free.TryPop(out var slot))
        {
            slot = _slots.Count;
            _slots.Add(default);
        }

        _slots[slot] = (place, color);
        if (_slots.Count > _multi.InstanceCount)
        {
            _multi.InstanceCount = Math.Max(64, _multi.InstanceCount * 2);
            for (var i = 0; i < _slots.Count; i++)
            {
                Write(i);
            }
        }
        else
        {
            Write(slot);
        }

        _multi.VisibleInstanceCount = _slots.Count;
        return (this, slot);
    }

    public void Remove(int slot)
    {
        _slots[slot] = (Hidden, default);
        Write(slot);
        _free.Push(slot);
    }

    public void Clear()
    {
        _slots.Clear();
        _free.Clear();
        _multi.VisibleInstanceCount = 0;
    }

    private void Write(int slot)
    {
        _multi.SetInstanceTransform(slot, _slots[slot].Place);
        _multi.SetInstanceColor(slot, _slots[slot].Color);
    }
}

internal static class KnownObjectExtensions
{
    public static MapPosition VisitPosition(this KnownObject known) =>
        known.Position.Offset(known.Footprint.VisitOffset.Dx, known.Footprint.VisitOffset.Dy);
}
