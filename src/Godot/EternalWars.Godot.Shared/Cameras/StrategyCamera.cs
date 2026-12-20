using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Cameras;

public readonly record struct AdventureView(Vector3 Focus, float Distance, float Yaw, float Lift, bool Cinematic);

/// <summary>
/// Strategy camera (ADR-022): tilted 15–30° from vertical, rotatable ±45° around the vertical axis, zoomable from 7 to 28 m. Zooming in tilts
/// towards 30° for a more cinematic view; zooming out looks more top-down. WASD pans relative to the current rotation, Q/E rotate, a notch of
/// the mouse wheel moves it <see cref="ZoomStep"/> closer or farther (<see cref="MapCamera"/>).
/// </summary>
public partial class StrategyCamera : MapCamera
{
    private MapViewContext? _context;
    private float _zoomTarget;
    private float _zoomSpeed;
    private float _panX, _panY;
    private float _lift, _targetLift;
    private bool _refreshHeight = true;
    private float _playFov;
    private const float FramingDistance = 11.55f;
    private const float TownDistance = 14.35f;
    private const float Arc = 34f;
    private readonly CameraAttributesPractical _lens = new()
    {
        DofBlurAmount = 0.0525f,
        DofBlurNearEnabled = true, DofBlurFarEnabled = true,
        DofBlurNearTransition = 3f, DofBlurFarTransition = 3f,
    };
    private (AdventureView From, float Time)? _flyover;

    public StrategyCamera() : base(LaunchArguments.GeometryReferenceCamera ? 16f : 15f)
    {
        (MinDistance, MaxDistance) = LaunchArguments.GeometryReferenceCamera ? (6f, 40f) : (7f, 28f);
        _zoomTarget = Distance;
    }

    public bool Cinematic { get; private set; }

    public bool DepthOfField { get; set; } = true;

    public AdventureView View => new(Focus, Distance, YawDegrees, _lift, Cinematic);

    protected override float LookHeight => Focus.Y + _lift;

    protected override float Tilt => Cinematic ? 51f : base.Tilt;

    public void Bind(MapViewContext context)
    {
        _context = context;
        _playFov = Fov;
        void ResetHeight()
        {
            _refreshHeight = true;
            _lift = _targetLift = 0f;
        }

        void ChangeLevel()
        {
            ResetHeight();
            FocusOn(new Vector3(Focus.X, -context.Level * MapSpace.LevelSpacing, Focus.Z));
        }

        this.WhileInTree(
            () => { context.ViewerChanged += ResetHeight; context.LevelChanged += ChangeLevel; },
            () => { context.ViewerChanged -= ResetHeight; context.LevelChanged -= ChangeLevel; });
        this.SubscribeWhileInTree<TilesRevealed>(context.Events, e =>
        {
            if (e.Player == context.Viewer) _refreshHeight = true;
        });
    }

    /// <summary>Distance to the ground focus in metres, including during a glide.</summary>
    public float FocusDistance => Distance;

    /// <summary>How far one notch of the wheel moves the camera towards the map or away from it.</summary>
    public float ZoomStep { get; set; } = 1.5f;

    /// <summary>The tilt goes from the most to the least over the whole zoom.</summary>
    protected override (float Near, float Far) TiltRange => (MinDistance, MaxDistance);

    // Camera3D's NOTIFICATION_BECAME_CURRENT and NOTIFICATION_LOST_CURRENT (the viewport sends them; C# has no names for them).
    private const int BecameCurrent = 50;
    private const int LostCurrent = 51;

    // Becoming the view again (a town or battle scene closed) or giving it up changes what a minimap frame shows, as a move does.
    public override void _Notification(int what)
    {
        if (what is BecameCurrent or LostCurrent)
        {
            RaiseMoved();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        var zoom = CameraActions.Zoom(@event);
        if (zoom != 0 && KeysBlocked?.Invoke() != true)
        {
            Zoom(-zoom);
        }
    }

    /// <summary>Zooms in by <paramref name="notches"/> of the wheel (out when negative): the minimap's zoom buttons (ADR-309).</summary>
    public void Zoom(int notches)
    {
        _flyover = null;
        _zoomTarget = Mathf.Clamp(_zoomTarget - (notches * ZoomStep), MinDistance, MaxDistance);
    }

    protected override void StopPan() => (_panX, _panY) = (0f, 0f);

    public override void FocusOn(Vector3 point)
    {
        _flyover = null;
        _refreshHeight = true;
        base.FocusOn(point);
    }

    protected override Vector2 PanTravel(Vector2 input, float dt) =>
        new Vector2(CameraMotion.Pan(input.X, ref _panX, dt), CameraMotion.Pan(input.Y, ref _panY, dt))
        * (Cinematic ? 0.45f : 1f);

    protected override bool AdvanceLens(float dt, bool moved)
    {
        if (moved) _flyover = null;
        if (_flyover is { } shot)
        {
            var time = shot.Time + dt;
            var t = StepEasing.Smooth(time / 4f);
            var turn = shot.From.Yaw <= 0f ? Arc : -Arc;
            YawDegrees = shot.From.Yaw + (turn * t);
            var end = Math.Min(shot.From.Distance, Math.Max(TownDistance - 0.85f, shot.From.Distance * 0.84f));
            Distance = _zoomTarget = Mathf.Lerp(shot.From.Distance, end, t);
            _flyover = time >= 4f ? null : (shot.From, time);
            RaiseZoomed();
            moved = true;
        }

        if (Distance != _zoomTarget)
        {
            Distance = CameraMotion.Zoom(Distance, _zoomTarget, ref _zoomSpeed, dt);
            RaiseZoomed();
            moved = true;
        }

        if (moved || _refreshHeight)
        {
            _targetLift = HeightForView();
            _refreshHeight = false;
            moved = true;
        }

        if (_lift != _targetLift)
        {
            _lift = Mathf.Lerp(_lift, _targetLift, CameraOrbit.Ease(7f, dt));
            if (Math.Abs(_targetLift - _lift) < 0.001f) _lift = _targetLift;
            moved = true;
        }

        return moved;
    }

    private float HeightForView()
    {
        // The recorded geometry poses predate terrain clearance (ADR-654).
        if (LaunchArguments.GeometryReferenceCamera || _context is not { } context) return 0f;
        var tile = MapSpace.ToMap(Focus, context.Level);
        var map = context.State.Map;
        var relief = map.Contains(tile) && context.IsExplored(tile)
            ? MapSpace.GroundY(map, context.Level, Focus.X, Focus.Z) - Focus.Y : 0f;
        return Cinematic ? Math.Max(0f, relief) + 1.15f : CameraMotion.Lift(relief, Distance);
    }

    /// <summary>Show a bookmark or return to the exact play framing. A shot never changes the map or the selected hero.</summary>
    public void Show(AdventureView view)
    {
        _flyover = null;
        _zoomSpeed = 0;
        Cinematic = view.Cinematic;
        Fov = Cinematic ? 39f : _playFov;
        Attributes = Cinematic && DepthOfField ? _lens : null;
        Distance = _zoomTarget = view.Distance;
        YawDegrees = view.Yaw;
        _lift = view.Lift;
        FocusOn(view.Focus);
        RaiseZoomed();
    }

    public void FrameCinematic()
    {
        var court = Courtyard();
        var shot = View with
        {
            Focus = court ?? Focus,
            Distance = Mathf.Clamp(Distance * 1.1f, court.HasValue ? TownDistance : FramingDistance, 24f),
            Yaw = YawDegrees == 0 ? -Arc / 2f : YawDegrees,
            Cinematic = true,
        };
        Show(shot);
        _lift = HeightForView();
        UpdateTransform();
    }

    // At a town gate the hero is at the near edge. Frame the courtyard so the skyline
    // fits too. Only use the footprint the viewer remembers and keep an unknown focus still.
    private Vector3? Courtyard()
    {
        if (_context is not { Viewer: { } viewer } context) return null;
        var tile = MapSpace.ToMap(Focus, context.Level);
        if (!context.State.Map.Contains(tile) || !context.IsExplored(tile)) return null;
        var memory = context.State.Memory;
        var site = memory.At(viewer, tile) ?? memory.At(viewer, tile.Offset(0, -1));
        if (site?.Definition.Town is null) return null;
        var centre = site.Position.Offset(site.Footprint.Width / 2, site.Footprint.Height / 2);
        return context.IsExplored(centre) ? MapSpace.ToWorld(centre) : null;
    }

    public void FlyOver()
    {
        if (!Cinematic) FrameCinematic();
        StopPan();
        _zoomSpeed = 0f;
        _flyover = (View, 0f);
    }

    protected override void UpdateTransform()
    {
        if (Cinematic && DepthOfField)
        {
            _lens.DofBlurFarDistance = Distance + 1.95f;
            _lens.DofBlurNearDistance = Distance - 2.24f;
        }

        base.UpdateTransform();
    }
}
