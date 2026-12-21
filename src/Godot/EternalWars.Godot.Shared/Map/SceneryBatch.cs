using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One hysteresis history per fitted batch with reviewed index buffers (ADR-658).</summary>
internal partial class SceneryBatch : MultiMeshInstance3D
{
    private static readonly ConditionalWeakTable<Viewport, View> Views = new();
    private View? _view;
    private Aabb _bounds;
    private float _bias;
    private float _applied;
    private float _appliedTextureSide;
    private bool _shown;
    private SceneryDetail? _detail;
    internal MeshInstance3D? CachedShadow { get; set; }
    internal float FittedBias => _bias;

    public override void _EnterTree()
    {
        _shown = IsVisibleInTree();
        _view = Views.GetValue(GetViewport(), static viewport => new View(viewport));
        _view.Add(this);
    }

    public override void _ExitTree()
    {
        _view?.Remove(this);
        _view = null;
        _detail = null;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged)
        {
            _shown = IsVisibleInTree();
            _detail = null;
            _view?.Queue();
        }
    }

    internal void Bind(Aabb bounds, float bias)
    {
        // Keep hysteresis through an edit to the same group. A replacement
        // elsewhere starts fresh. Forward+ includes the motion margin.
        var fitted = bounds.Grow(ExtraCullMargin);
        if (_bias != bias || !_bounds.Intersects(fitted)) _detail = null;
        _bounds = fitted;
        _bias = bias;
        _view?.Queue();
    }

    internal static void Refresh(Viewport viewport)
    {
        if (Views.TryGetValue(viewport, out var view))
        {
            view.Queue();
        }
    }

    internal static void SetLodQuality(Viewport viewport, SceneryLodQuality quality) =>
        Views.GetValue(viewport, static view => new View(view)).SetLodQuality(quality);

    // An individually animated guard uses the same camera sample as the fixed batches.
    internal delegate void SelectDetail(Vector3 eye, float projection, float scale, SceneryLodQuality quality);

    internal static void Track(Viewport viewport, SelectDetail update) =>
        Views.GetValue(viewport, static view => new View(view)).Add(update);

    internal static void Untrack(Viewport viewport, SelectDetail update)
    {
        if (Views.TryGetValue(viewport, out var view)) view.Remove(update);
    }

    // Cover shares the same coalesced camera, lens and render-scale notifications.
    internal static void Track(GroundClutterView cover) =>
        Views.GetValue(cover.GetViewport(), static viewport => new View(viewport)).Add(cover);

    internal static void Untrack(GroundClutterView cover)
    {
        if (Views.TryGetValue(cover.GetViewport(), out var view))
        {
            view.Remove(cover);
        }
    }

    private void Select(Vector3 eye, bool orthographic, float projection, float scale, ReadOnlySpan<Plane> planes, SceneryLodQuality quality)
    {
        if (_bias == 0 || !_shown)
        {
            return;
        }

        // Match Forward+ on the map's identity batches. The per-copy scale is already in the bias.
        var distance = orthographic ? 1f : eye.DistanceTo(eye.Clamp(_bounds.Position, _bounds.End));
        var pixels = distance == 0 ? float.PositiveInfinity : _bias * 150f * projection / distance;
        // The native renderer still chooses the index buffer. Scale its bias by the same
        // preference as the hysteresis input or the texture can switch without the mesh.
        var distanceScale = SceneryDetailBands.ScalePixels(1f, quality);
        var lodPixels = pixels * distanceScale;
        var detail = SceneryDetailBands.Select(lodPixels, _detail);
        // Keep a useful bias for shadow casters outside the view. Start fresh on re-entry.
        _detail = InView(planes) ? detail : null;

        var textureSide = SceneryDetailBands.TextureSide(detail);
        if (_appliedTextureSide != textureSide)
        {
            SetInstanceShaderParameter("scenery_texture_side", (float)textureSide);
            _appliedTextureSide = textureSide;
        }

        var bias = _bias * scale * distanceScale * SceneryDetailBands.NativeBias(detail, lodPixels);
        if (bias != _applied)
        {
            LodBias = _applied = bias;
            if (CachedShadow is not null) CachedShadow.LodBias = bias;
        }
    }

    private bool InView(ReadOnlySpan<Plane> planes)
    {
        foreach (var plane in planes)
        {
            if (plane.IsPointOver(_bounds.GetSupport(-plane.Normal)))
            {
                return false;
            }
        }

        return true;
    }

    // Sample the final camera once after a move, resize, quality change or dirty upload.
    // No work on idle frames, and ordinary map meshes never join this set.
    private sealed class View
    {
        private readonly Viewport _viewport;
        private readonly HashSet<SceneryBatch> _batches = [];
        private readonly HashSet<GroundClutterView> _cover = [];
        private readonly HashSet<SelectDetail> _individuals = [];
        private readonly Callable _update;
        private bool _queued;
        private SceneryLodQuality _lodQuality = SceneryLodQuality.Medium;

        public View(Viewport viewport)
        {
            _viewport = viewport;
            _update = Callable.From(Update);
            viewport.SizeChanged += Queue;
        }

        public void Add(SceneryBatch batch)
        {
            _batches.Add(batch);
            Queue();
        }

        public void Remove(SceneryBatch batch)
        {
            _batches.Remove(batch);
            ReleaseIfEmpty();
        }

        public void Add(GroundClutterView cover)
        {
            _cover.Add(cover);
            Queue();
        }

        public void Remove(GroundClutterView cover)
        {
            _cover.Remove(cover);
            ReleaseIfEmpty();
        }

        public void Add(SelectDetail update)
        {
            _individuals.Add(update);
            Queue();
        }

        public void Remove(SelectDetail update)
        {
            _individuals.Remove(update);
            ReleaseIfEmpty();
        }

        private bool Empty => _batches.Count == 0 && _cover.Count == 0 && _individuals.Count == 0;

        private void ReleaseIfEmpty()
        {
            if (Empty)
            {
                _viewport.SizeChanged -= Queue;
                Views.Remove(_viewport);
            }
        }

        public void Queue()
        {
            if (!_queued)
            {
                _queued = true;
                _update.CallDeferred();
            }
        }

        public void SetLodQuality(SceneryLodQuality quality)
        {
            if (_lodQuality != quality)
            {
                _lodQuality = quality;
                Queue();
            }
        }

        private void Update()
        {
            _queued = false;
            if (Empty || _viewport.GetCamera3D() is not { } camera)
            {
                return;
            }

            var pose = camera.GetCameraTransform();
            var lens = camera.GetCameraProjection();
            Span<Plane> planes = stackalloc Plane[6];
            for (var i = 0; i < planes.Length; i++)
            {
                planes[i] = pose * lens.GetProjectionPlane((Projection.Planes)i);
            }

            var orthographic = camera.Projection == Camera3D.ProjectionType.Orthogonal;
            var scale = _viewport.Scaling3DScale;
            // Half the render width times P00 works for both perspective and the editor's
            // top-down view. The 4.8 managed GetLodMultiplier doubles orthographic density.
            var projection = _viewport.GetTexture().GetWidth() * scale * 0.5f * lens.X.X;
            foreach (var update in _individuals)
            {
                update(pose.Origin, projection, scale, _lodQuality);
            }

            foreach (var cover in _cover)
            {
                cover.SelectDensity(pose, orthographic, projection);
            }

            foreach (var batch in _batches)
            {
                batch.Select(pose.Origin, orthographic, projection, scale, planes, _lodQuality);
            }
        }
    }
}
