using Godot;

namespace EternalWars.Godot.Shared.Cameras;

/// <summary>Where the editor's camera looks from: what a bookmark keeps (ADR-260).</summary>
public sealed record EditorCameraView(Vector3 Focus, float Distance, float YawDegrees, bool TopDown);

/// <summary>
/// The map editor's camera (ADR-260), beside the game's <see cref="StrategyCamera"/> (<see cref="MapCamera"/>): tilted like it (15–30° from
/// vertical, more tilted closer) or straight down and orthographic (<see cref="TopDown"/>), and it goes far enough out to show the largest map.
/// WASD pans relative to the rotation, Q/E rotate, the wheel zooms by a share of the distance, and dragging with the middle button moves the
/// map with the pointer. <see cref="Frame"/> fits an area of the map into the view: the whole map (Home) or the selection (F). While the app
/// blocks the keys (<see cref="MapCamera.KeysBlocked"/>), the wheel and the middle button do nothing either.
/// </summary>
public partial class EditorCamera : MapCamera
{
    /// <summary>The view's room around a framed area, in tiles on each side.</summary>
    private const float FrameMargin = 2f;

    private bool _topDown;
    private Vector3? _grabbed;

    public EditorCamera() : base(16f) => (MinDistance, MaxDistance) = (3f, 400f);

    internal Rect2[] OpaqueDocks { get; private set; } = [];
    internal event Action? DocksChanged;

    /// <summary>The conservative, opaque interiors used for the editor depth mask, in viewport coordinates.</summary>
    public void SetOpaqueDocks(Rect2[] docks)
    {
        ArgumentNullException.ThrowIfNull(docks);
        if (OpaqueDocks.AsSpan().SequenceEqual(docks)) return;
        OpaqueDocks = docks;
        DocksChanged?.Invoke();
    }

    /// <summary>
    /// How strongly one notch of the wheel zooms: at the camera's own 1.5 a notch divides or multiplies its distance by 1.15, so a notch
    /// feels the same close up and over a whole large map.
    /// </summary>
    public float ZoomStep { get; set; } = 1.5f;

    /// <summary>Straight down instead of tilted.</summary>
    public bool TopDown
    {
        get => _topDown;
        set
        {
            _topDown = value;
            UpdateTransform();
        }
    }

    /// <summary>Where it looks from now, for a bookmark.</summary>
    public EditorCameraView View => new(Focus, Distance, YawDegrees, _topDown);

    /// <summary>The tilt goes from the most to the least between the game camera's nearest and farthest; farther out it stays.</summary>
    protected override (float Near, float Far) TiltRange => (6f, 40f);

    /// <summary>Looks from a bookmarked view again.</summary>
    public void Show(EditorCameraView view)
    {
        (Focus, Distance, YawDegrees, _topDown) = (view.Focus, Mathf.Clamp(view.Distance, MinDistance, MaxDistance), view.YawDegrees, view.TopDown);
        UpdateTransform();
        RaiseZoomed();
    }

    /// <summary>
    /// Fits the ground between <paramref name="min"/> and <paramref name="max"/> (world corners, the height of <paramref name="min"/> taken as
    /// the ground's) into <paramref name="view"/> (the part of the screen the map is seen in, between the panels; the whole viewport when
    /// null) with a little room around it: the camera comes as close as that allows and the area's middle shows in the middle of the view.
    /// </summary>
    public void Frame(Vector3 min, Vector3 max, Rect2? view = null)
    {
        if (!IsInsideTree())
        {
            return;
        }

        var screen = GetViewport().GetVisibleRect().Size;
        var shown = view is { Size.X: > 0, Size.Y: > 0 } given ? given : new Rect2(Vector2.Zero, screen);
        var half = (new Vector2(Math.Abs(max.X - min.X), Math.Abs(max.Z - min.Z)) / 2) + (Vector2.One * FrameMargin);

        // The yaw turns the area in the view: its extent along the view's sides is what has to fit, in the share of the screen the view takes.
        var yaw = Mathf.DegToRad(YawDegrees);
        var (cos, sin) = (Math.Abs(Mathf.Cos(yaw)), Math.Abs(Mathf.Sin(yaw)));
        var across = (half.X * cos) + (half.Y * sin);
        var along = (half.X * sin) + (half.Y * cos);
        var tan = Mathf.Tan(Mathf.DegToRad(Fov) / 2); // the field of view is the screen's height
        var tanHigh = tan * shown.Size.Y / screen.Y;
        var tanWide = tan * shown.Size.X / screen.Y;
        var straightDown = Mathf.Clamp(Math.Max(along / tanHigh, across / tanWide), MinDistance, MaxDistance);

        // Straight down that distance is exact. Tilted, the near edge shows larger than the far one, so the distance is searched: the
        // nearest at which the area's corners, with the room, all show inside the view once its middle is centred.
        var middle = new Vector3((min.X + max.X) / 2, min.Y, (min.Z + max.Z) / 2);
        Vector3[] corners =
        [
            middle + new Vector3(-half.X, 0, -half.Y), middle + new Vector3(half.X, 0, -half.Y),
            middle + new Vector3(-half.X, 0, half.Y), middle + new Vector3(half.X, 0, half.Y),
        ];
        bool Fits(float distance)
        {
            Distance = distance;
            Centre(middle, shown);
            return corners.All(c => !IsPositionBehind(c) && shown.Grow(0.5f).HasPoint(UnprojectPosition(c)));
        }

        if (!_topDown && !Fits(straightDown))
        {
            var (near, far) = (straightDown, straightDown);
            while (far < MaxDistance && !Fits(far))
            {
                (near, far) = (far, Math.Min(far * 1.5f, MaxDistance));
            }

            for (var step = 0; step < 24 && far - near > 0.01f; step++)
            {
                var mid = (near + far) / 2;
                if (Fits(mid))
                {
                    far = mid;
                }
                else
                {
                    near = mid;
                }
            }

            straightDown = far;
        }

        Distance = straightDown;
        Centre(middle, shown);
        RaiseZoomed();
    }

    /// <summary>
    /// Looks at <paramref name="point"/> (its height taken as the ground's) so that it shows in the middle of <paramref name="view"/> (the
    /// whole viewport when null), the distance and the turn kept.
    /// </summary>
    public void Centre(Vector3 point, Rect2? view = null)
    {
        Focus = point;
        UpdateTransform();
        if (!IsInsideTree() || view is not { Size.X: > 0, Size.Y: > 0 } shown)
        {
            return;
        }

        // A move along the ground's plane moves every ground point under the screen by the same amount, so one step is exact.
        if (GroundAt(shown.GetCenter()) is { } under)
        {
            Focus += point - under;
            UpdateTransform();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (KeysBlocked?.Invoke() == true)
        {
            return;
        }

        switch (CameraActions.Zoom(@event))
        {
            case var direction when direction != 0:
                var share = 1f + (ZoomStep / 10f);
                Distance = Mathf.Clamp(direction < 0 ? Distance / share : Distance * share, MinDistance, MaxDistance);
                UpdateTransform();
                RaiseZoomed();
                break;
            case 0 when @event.IsActionPressed(CameraActions.Grab):
                _grabbed = GroundAt(GetViewport().GetMousePosition());
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    /// <summary>
    /// While the middle button is held after a press on the map, the ground point it grabbed stays under the pointer. Followed here, before
    /// the panels see the events, so the drag goes on over them and ends wherever the button is let go.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (_grabbed is not { } grabbed)
        {
            return;
        }

        switch (@event)
        {
            case InputEvent release when release.IsActionReleased(CameraActions.Grab):
                _grabbed = null;
                break;
            case InputEventMouseMotion when !Input.IsActionPressed(CameraActions.Grab):
                _grabbed = null; // let go where no release reached the window
                break;
            case InputEventMouseMotion motion when GroundAt(motion.Position) is { } under:
                Focus += grabbed - under;
                UpdateTransform();
                break;
        }
    }

    /// <summary>Tilted as <see cref="MapCamera"/> places it, or straight down and orthographic (<see cref="TopDown"/>).</summary>
    protected override void UpdateTransform()
    {
        if (!IsInsideTree())
        {
            return;
        }

        if (_topDown)
        {
            // Straight down and orthographic, like a plan: every tile the same size, a wall hides nothing behind it. The view's height
            // is what the perspective camera showed at the focus, so zoom, Home and the bookmarks frame the same ground. The far side
            // (north, -Z) at the top of the screen as in the tilted view.
            var size = 2f * Distance * Mathf.Tan(Mathf.DegToRad(Fov) / 2f);
            if (Projection != ProjectionType.Orthogonal || !Mathf.IsEqualApprox(Size, size))
            {
                SetOrthogonal(size, Near, Far);
            }

            LookAtFromPosition(Focus + (Vector3.Up * Distance), Focus, Vector3.Forward.Rotated(Vector3.Up, Mathf.DegToRad(YawDegrees)));
            RaiseMoved();
            return;
        }

        if (Projection != ProjectionType.Perspective)
        {
            SetPerspective(Fov, Near, Far);
        }

        base.UpdateTransform();
    }
}
