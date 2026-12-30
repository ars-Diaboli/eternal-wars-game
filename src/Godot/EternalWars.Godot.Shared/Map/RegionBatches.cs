using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Owns the level’s region meshes and coalesces their writes into one deferred upload.</summary>
internal sealed class RegionBatches
{
    private readonly MapObjectsView _owner;
    private readonly Action _prepare;
    private readonly Func<int> _level;
    private readonly HashSet<CellBatch> _changedBatches = [];
    private readonly Callable _upload;
    private bool _uploadPending;
    private bool _preparePending;
    private EditorCamera? _camera;
    private EditorOcclusion? _occlusion;
    private SceneryVisibility? _visibility;
    private ShadowFrustum? _shadows;
    private TreeWindAtlas? _wind;
    private bool _viewChanged;
    private readonly List<CellBatch> _scenery = [];
    private readonly Dictionary<ArrayMesh, TreeShadowLevels> _trees = [];
    internal enum Contact { None, Foundation, Scenery, Field }
    private readonly Dictionary<(object Look, int X, int Y, int FitTiles, Contact Ground, bool Site), CellBatch> _batches = [];

    public RegionBatches(MapObjectsView owner, Func<int> level, Action prepare)
    {
        (_owner, _level, _prepare) = (owner, level, prepare);
        _upload = Callable.From(Upload);
    }

    public int Count => _batches.Count;
    public BuildingOccluders? Buildings { get; private set; }

    public void EnableBuildingOcclusion() => Buildings = new(_owner);

    public void Follow(MapViewContext context)
    {
        _visibility = context.SceneryVisibility;
        _shadows = new ShadowFrustum();
        if (!LaunchArguments.LegacyTreeWind) _wind = new TreeWindAtlas(_owner, context);
        void RefreshWind()
        {
            foreach (var batch in _scenery) batch.RefreshWind();
            ViewChanged();
        }
        void RefreshShownLevel()
        {
            if (context.Level == _level()) ViewChanged();
        }

        _owner.WhileInTree(() =>
        {
            context.SceneryVisibility.Changed += RefreshShownLevel;
            context.GroundQualityChanged += RefreshWind;
            context.AtmosphereChanged += ViewChanged;
            _owner.VisibilityChanged += ViewChanged;
            RefreshShownLevel();
        }, () =>
        {
            context.SceneryVisibility.Changed -= RefreshShownLevel;
            context.GroundQualityChanged -= RefreshWind;
            context.AtmosphereChanged -= ViewChanged;
            _owner.VisibilityChanged -= ViewChanged;
            _wind?.Disable();
        });
    }

    public void Follow(EditorCamera camera)
    {
        _owner.WhileInTree(() =>
        {
            _camera = camera;
            camera.Moved += ViewChanged;
            camera.DocksChanged += ViewChanged;
            ViewChanged();
        }, () =>
        {
            camera.Moved -= ViewChanged;
            camera.DocksChanged -= ViewChanged;
            _camera = null;
        });
    }

    private void ViewChanged()
    {
        _viewChanged = true;
        ScheduleUpload();
    }

    // Batches with a different material or instance uniform must use separate nodes.
    private readonly record struct DetailLook(Mesh Mesh, Material? Finish, bool Winter);

    public static object MeshLook(Mesh mesh, Material? finish, SceneryModel model) =>
        model.Small ? new DetailLook(mesh, finish, model.WinterBatch) :
        model.WinterBatch ? (mesh, true) : finish is null ? mesh : (mesh, finish);

    /// <summary>
    /// The batch of <paramref name="look"/> (a shape's unit, a model's mesh, an effect) in the square of tiles <paramref name="at"/> lies in; one made now
    /// takes <paramref name="overlay"/> as its material overlay (a pickup's model, whose meshes no other object uses).
    /// </summary>
    public CellBatch Batch(object look, Func<Mesh>? mesh, Vector3 at, Material? overlay = null, Material? finish = null,
        int? fitTiles = null, bool winter = false, bool guard = false, Contact contact = Contact.None, bool site = false)
    {
        if (look is DetailLook) fitTiles = 8;
        var side = (fitTiles ?? MapObjectsView.RegionTiles) * MapSpace.TileSize;
        var key = (look, X: Mathf.FloorToInt((at.X + (MapSpace.TileSize / 2)) / side),
            Y: Mathf.FloorToInt((at.Z + (MapSpace.TileSize / 2)) / side), fitTiles ?? 0,
            Ground: look is DetailLook ? Contact.None : contact, Site: site);
        if (!_batches.TryGetValue(key, out var batch))
        {
            // The square's bounds (a tile past its edges for the boxes' overhang, the level's whole height range and more), so the renderer
            // culls it whole however its instances lie, the freed ones too.
            var floor = -_level() * MapSpace.LevelSpacing;
            var corner = new Vector3((key.X * side) - (MapSpace.TileSize * 1.5f), floor - 8f, (key.Y * side) - (MapSpace.TileSize * 1.5f));
            var bounds = new Aabb(corner, new Vector3(side + (MapSpace.TileSize * 2), 20f, side + (MapSpace.TileSize * 2)));
            // Shared effects use the mesh itself as the key, avoiding a factory allocation per light.
            // Deforming furrows need native shadows with the same vertex displacement.
            var shadows = key.Ground == Contact.Scenery && fitTiles.HasValue ? _shadows : null;
            var model = mesh is null ? (Mesh)look : mesh();
            var tree = shadows is not null && finish is null && overlay is null ? TreeLevels(model) : null;
            var rise = key.Ground == Contact.Field ? 0.65f * MapSpace.TileSize : 0f;
            batch = new CellBatch(model, fitTiles.HasValue ? null : bounds, Changed, finish, guard, shadows, winter, tree, _wind, rise, site);
            if (shadows is not null && fitTiles == MapObjectsView.RegionTiles &&
                model.ResourceName.StartsWith("tree_", StringComparison.Ordinal))
            {
                batch.EnableCloseTrees();
            }
            if (contact is Contact.Scenery or Contact.Field && fitTiles.HasValue && _camera is not null)
            {
                _scenery.Add(batch);
                batch.ViewChanged(_occlusion);
            }
            else if (shadows is not null)
            {
                _scenery.Add(batch);
            }
            batch.Node.MaterialOverlay = overlay;
            if (key.Ground != Contact.None) batch.Node.SetInstanceShaderParameter("scenery_batch", true);
            // Contact on a small site or mine must not opt it into scenery lighting or occlusion.
            if (site) batch.Node.SetInstanceShaderParameter("site_batch", true);
            if (site || key.Ground is Contact.Scenery or Contact.Field)
                batch.Node.SetInstanceShaderParameter("scenery_contact", new Vector2(rise, MapSpace.WaterY(_level())));
            if (look is DetailLook)
            {
                batch.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                batch.Node.VisibilityRangeEnd = GroundClutterView.RangeEnd;
                batch.Node.VisibilityRangeEndMargin = GroundClutterView.FadeMargin;
                batch.Node.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
            }
            if (winter)
            {
                batch.Node.SetInstanceShaderParameter("winter_batch", true);
            }

            _owner.AddChild(batch.Node);
            _batches[key] = batch;
        }

        return batch;
    }

    private TreeShadowLevels? TreeLevels(Mesh model)
    {
        if (model is not ArrayMesh source || !source.ResourceName.StartsWith("tree_", StringComparison.Ordinal)) return null;
        if (_trees.TryGetValue(source, out var levels)) return levels;
        if (!Foliage.HasSeparateWood(source)) return null;
        return _trees[source] = new TreeShadowLevels(source);
    }

    /// <summary>A batch's instances changed: it goes up once, at the end of the frame, however many changes it had.</summary>
    private void Changed(CellBatch batch)
    {
        _changedBatches.Add(batch);
        QueueUpload();
    }

    public void QueueUpload()
    {
        _preparePending = true;
        ScheduleUpload();
    }

    private void ScheduleUpload()
    {
        if (!_uploadPending)
        {
            _uploadPending = true;
            _upload.CallDeferred();
        }
    }

    public void Release()
    {
        Buildings?.Release();
        _wind?.Release();
        _wind = null;
        foreach (var batch in _batches.Values)
        {
            batch.Release();
        }

        _batches.Clear();
        foreach (var tree in _trees.Values) tree.Release();
        _trees.Clear();
        _scenery.Clear();
        _changedBatches.Clear();
    }

    private void Upload()
    {
        if (!GodotObject.IsInstanceValid(_owner))
        {
            return;
        }

        if (_preparePending)
        {
            _prepare();
            Buildings?.Upload();
            _preparePending = false;
        }
        _uploadPending = false;
        if (_viewChanged)
        {
            _viewChanged = false;
            if (_shadows is not null)
            {
                _visibility!.Project(_shadows, _level());
                foreach (var batch in _scenery) batch.ShadowsChanged();
            }
            else
            {
                if (_camera is { Environment: null, OpaqueDocks.Length: > 0 } camera)
                {
                    _occlusion ??= new EditorOcclusion();
                    _occlusion.Update(camera);
                }
                else
                {
                    _occlusion = null;
                }

                foreach (var batch in _scenery) batch.ViewChanged(_occlusion);
            }
        }

        foreach (var batch in _changedBatches)
        {
            batch.Upload();
        }

        _changedBatches.Clear();
        _wind?.Flush();
    }
}
