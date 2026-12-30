using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Cameras;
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

    internal static void Track(RiderFigure rider) =>
        Views.GetValue(rider.GetViewport(), static viewport => new View(viewport)).Add(rider);

    internal static void Untrack(RiderFigure rider)
    {
        if (Views.TryGetValue(rider.GetViewport(), out var view)) view.Remove(rider);
    }

    internal static void Refresh(RiderFigure rider)
    {
        // A step can move the figure under a stationary camera. Reuse the last
        // lens and frustum without scheduling an update for every scenery group.
        if (Views.TryGetValue(rider.GetViewport(), out var view)) view.Refresh(rider);
    }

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

    private void Select(in MapLodCamera camera)
    {
        if (_bias == 0 || !_shown)
        {
            return;
        }

        // On an identity batch the per-copy scale is already in the fitted bias.
        var bias = camera.Select(_bounds, _bias, 1f, ref _detail);
        if (bias != _applied)
        {
            LodBias = _applied = bias;
            if (CachedShadow is not null) CachedShadow.LodBias = bias;
        }
    }

    // Sample the final camera once after a move, resize, quality change or dirty upload.
    // No work on idle frames, and ordinary map meshes never join this set.
    private sealed class View
    {
        private readonly Viewport _viewport;
        private readonly HashSet<SceneryBatch> _batches = [];
        private readonly HashSet<RiderFigure> _riders = [];
        private readonly HashSet<GroundClutterView> _cover = [];
        private readonly HashSet<SelectDetail> _individuals = [];
        private readonly Plane[] _planes = new Plane[6];
        private MapLodCamera _sample;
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

        public void Add(RiderFigure rider)
        {
            _riders.Add(rider);
            Queue();
        }

        public void Remove(RiderFigure rider)
        {
            _riders.Remove(rider);
            ReleaseIfEmpty();
        }

        public void Refresh(RiderFigure rider)
        {
            if (!_queued && _sample.Projection > 0) rider.Select(_sample);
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

        private bool Empty => _batches.Count == 0 && _riders.Count == 0 && _cover.Count == 0 && _individuals.Count == 0;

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
            for (var i = 0; i < _planes.Length; i++)
            {
                _planes[i] = pose * lens.GetProjectionPlane((Projection.Planes)i);
            }

            var orthographic = camera.Projection == Camera3D.ProjectionType.Orthogonal;
            var scale = _viewport.Scaling3DScale;
            // Half the render width times P00 works for both perspective and the editor's
            // top-down view. The 4.8 managed GetLodMultiplier doubles orthographic density.
            var projection = _viewport.GetTexture().GetWidth() * scale * 0.5f * lens.X.X;
            _sample = new MapLodCamera(pose.Origin, orthographic, projection, scale, _planes,
                SceneryDetailBands.ScalePixels(1f, _lodQuality));
            foreach (var rider in _riders) rider.Select(_sample);
            foreach (var update in _individuals)
            {
                update(pose.Origin, projection, scale, _lodQuality);
            }

            var close = !orthographic && camera is StrategyCamera
                { Cinematic: false, FocusDistance: < SceneryDetailBands.CloseRegionDistance };
            foreach (var cover in _cover)
            {
                cover.SelectDensity(pose, orthographic, projection, close);
            }

            foreach (var batch in _batches)
            {
                batch.Select(_sample);
            }
        }
    }
}
