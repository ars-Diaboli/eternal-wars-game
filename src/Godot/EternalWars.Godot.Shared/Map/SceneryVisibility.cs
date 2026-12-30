using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One source of camera and sun changes for the game's scenery batches.</summary>
internal sealed class SceneryVisibility
{
    private StrategyCamera? _camera;
    private Vector3 _sun;
    private DirectionalLight3D? _light;
    private Vector3 _rotation;
    private bool _fourCascades;
    private bool _sunSettled;
    private ShadowReceivers? _receivers;

    public event Action? Changed;

    // FSR2 needs stable instance order and the previous frame's wind for
    // motion vectors. The wind texture stores only the current frame.
    public bool TemporalTrees { get; private set; }

    public void SetTemporalTrees(bool enabled)
    {
        if (TemporalTrees == enabled) return;
        TemporalTrees = enabled;
        Refresh();
    }

    public void Bind(AtmosphereView owner, StrategyCamera camera, MapViewContext context)
    {
        var viewport = camera.GetViewport();
        void SetViewer()
        {
            if (context.Viewer is { } viewer && !LaunchArguments.FullShadowReach)
            {
                _receivers ??= new ShadowReceivers(context.State.Map, MapSpace.TileSize, MapSpace.LevelSpacing);
                _receivers.SetViewer(context.State.Fog, viewer);
            }
            else _receivers = null;
            Refresh();
        }

        owner.WhileInTree(() =>
        {
            _camera = camera;
            camera.Moved += Refresh;
            viewport.SizeChanged += Refresh;
            context.LevelChanged += Refresh;
            context.ViewerChanged += SetViewer;
            SetViewer();
        }, () =>
        {
            camera.Moved -= Refresh;
            viewport.SizeChanged -= Refresh;
            context.LevelChanged -= Refresh;
            context.ViewerChanged -= SetViewer;
            _camera = null;
            _receivers = null;
        });
        owner.SubscribeWhileInTree<TilesRevealed>(context.Events, e =>
        {
            // A reveal can only shorten an existing sweep. Use it at the next
            // scheduled visibility update without forcing another full upload.
            if (context.Viewer == e.Player) _receivers?.Reveal(e.Positions);
        });
    }

    private void Refresh() => Changed?.Invoke();

    public void SetSun(DirectionalLight3D sun, Vector3 rotation, bool fourCascades, bool settled)
    {
        _light = sun;
        if (_rotation == rotation && _fourCascades == fourCascades && _sunSettled == settled) return;
        _sunSettled = settled;
        _rotation = rotation;
        _fourCascades = fourCascades;
        _sun = -sun.GlobalBasis.Z;
        Refresh();
    }

    public void Project(ShadowFrustum view, int level)
    {
        if (!GodotObject.IsInstanceValid(_camera) || _camera is not { Current: true } camera)
        {
            view.Set([], default, 0);
            return;
        }

        var pose = camera.GetCameraTransform();
        var lens = camera.GetCameraProjection();
        // Most scenery misses the sides during a pan. Test those first so both
        // the camera and swept shadow tests can reject it before checking depth.
        ReadOnlySpan<Projection.Planes> order =
        [
            Projection.Planes.Left, Projection.Planes.Top, Projection.Planes.Right,
            Projection.Planes.Bottom, Projection.Planes.Near, Projection.Planes.Far,
        ];
        Span<System.Numerics.Plane> planes = stackalloc System.Numerics.Plane[order.Length];
        for (var i = 0; i < planes.Length; i++)
        {
            var side = pose * lens.GetProjectionPlane(order[i]);
            var normal = side.Normal;
            planes[i] = new(normal.X, normal.Y, normal.Z, -side.D);
        }

        // A map-wide lower bound also covers water beds without reading unexplored terrain.
        var floor = ((float)ReliefLimits.StoredMin / ReliefLimits.StepsPerCell * MapSpace.TileSize) - (level * MapSpace.LevelSpacing);
        var distance = camera.Cinematic ? float.PositiveInfinity : camera.FocusDistance;
        System.Numerics.Plane lastSplit = default;
        if (_fourCascades && !LaunchArguments.UnsplitTreeShadows && _light is { ShadowEnabled: true } sun)
        {
            var end = Math.Min(camera.Far, sun.DirectionalShadowMaxDistance);
            var depth = Mathf.Lerp(camera.Near, end, sun.DirectionalShadowSplit3);
            var forward = -pose.Basis.Z;
            lastSplit = new(new(forward.X, forward.Y, forward.Z), -forward.Dot(pose.Origin) - depth);
        }

        System.Numerics.Vector3 light = new(_sun.X, _sun.Y, _sun.Z);
        LeafProjection leaves = default;
        if (!LaunchArguments.FullLeafShadows && !camera.Cinematic && camera.Projection == Camera3D.ProjectionType.Perspective)
        {
            var size = camera.GetViewport().GetTexture().GetSize();
            var axis = -pose.Basis.Z;
            var focal = 0.5f * Math.Max(size.X * lens.X.X, size.Y * lens.Y.Y);
            var eye = pose.Origin;
            leaves = new(new(eye.X, eye.Y, eye.Z), new(axis.X, axis.Y, axis.Z), light, size.X, size.Y, focal);
        }

        var origin = pose.Origin;
        var direction = TemporalTrees || LaunchArguments.LegacyTreeSubmission ? default : -pose.Basis.Z;
        view.Set(planes, light, floor, distance, _fourCascades, lastSplit, leaves,
            _receivers, level, new(origin.X, origin.Y, origin.Z), _sunSettled,
            new(direction.X, direction.Y, direction.Z));
    }
}
