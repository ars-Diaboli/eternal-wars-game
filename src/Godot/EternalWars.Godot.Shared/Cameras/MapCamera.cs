using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Cameras;

/// <summary>
/// A camera over the adventure map (ADR-022, ADR-456): the game's <see cref="StrategyCamera"/> and the editor's <see cref="EditorCamera"/>.
/// It circles a point of the ground, tilted 15–30° from vertical (more tilted closer) and turned up to ±45° round the vertical. WASD pans
/// relative to the turn, faster the farther out it is; Q/E turn it. How the wheel zooms, and how far, is each camera's own. It jumps to a point
/// (<see cref="FocusOn"/>) or glides there (<see cref="GlideTo"/>, ADR-485): a new turn's hero, a computer's hero coming into sight.
/// </summary>
public abstract partial class MapCamera : Camera3D, IMapCamera
{
    /// <summary>The distance the camera starts at: 100 % zoom.</summary>
    private readonly float _defaultDistance;

    protected MapCamera(float defaultDistance) => (_defaultDistance, Distance) = (defaultDistance, defaultDistance);

    private static readonly string[] CameraKeys = [CameraActions.LeftTurn, CameraActions.RightTurn, CameraActions.Forward, CameraActions.Left, CameraActions.Back, CameraActions.Right];

    private readonly HashSet<string> _ignored = [];

    /// <summary>The shortest and the longest glide, in seconds; between them it takes longer the farther it goes.</summary>
    public const float MinGlideSeconds = 0.35f, MaxGlideSeconds = 0.9f;

    /// <summary>The glide under way, if any: from, to, how long it has run, how long it takes.</summary>
    private (Vector3 From, Vector3 To, float Time, float Length)? _glide;

    public float PanSpeed { get; set; } = 12f;

    public float RotateSpeedDegrees { get; set; } = 90f;

    public float MinDistance { get; set; }

    public float MaxDistance { get; set; }

    public float MinTiltFromVertical { get; set; } = 15f;

    public float MaxTiltFromVertical { get; set; } = 30f;

    public float MaxYawDegrees { get; set; } = 45f;

    /// <summary>The zoom in percent of the distance the camera starts at: closer is more.</summary>
    public int ZoomPercent => Mathf.RoundToInt(_defaultDistance / Distance * 100f);

    /// <summary>
    /// Asked every frame: true while the app shows something over the map that takes the keyboard (a dialog, another page), so the camera
    /// keys do nothing. Not set: the keys always work.
    /// </summary>
    public Func<bool>? KeysBlocked { get; set; }

    /// <summary>The zoom changed.</summary>
    public event Action? Zoomed;

    /// <inheritdoc/>
    public event Action? Moved;

    /// <summary>The ground point the camera looks at.</summary>
    protected Vector3 Focus { get; set; }

    /// <summary>How far the camera is from <see cref="Focus"/>.</summary>
    protected float Distance { get; set; }

    /// <summary>How far the camera is turned round the vertical, in degrees.</summary>
    protected float YawDegrees { get; set; }

    /// <summary>The distances between which the tilt goes from the most (close) to the least (far); beyond them it stays.</summary>
    protected abstract (float Near, float Far) TiltRange { get; }

    /// <summary>The camera looks at <paramref name="point"/> from where it is, its distance and turn kept.</summary>
    public virtual void FocusOn(Vector3 point)
    {
        StopPan();
        _glide = null;
        Focus = point;
        UpdateTransform();
    }

    /// <summary>
    /// The camera glides to look at <paramref name="point"/> (ADR-485): it eases off and lands softly, taking <see cref="MinGlideSeconds"/> to
    /// <see cref="MaxGlideSeconds"/> by the way it goes (0 for <paramref name="seconds"/>: it jumps). A pan with the keys or a jump stops it.
    /// </summary>
    public void GlideTo(Vector3 point, float? seconds = null)
    {
        StopPan();
        var length = seconds ?? Mathf.Clamp(MinGlideSeconds + (Focus.DistanceTo(point) * 0.012f), MinGlideSeconds, MaxGlideSeconds);
        if (length <= 0f || !IsInsideTree() || Focus.DistanceSquaredTo(point) < 0.0001f)
        {
            FocusOn(point);
            return;
        }

        _glide = (Focus, point, 0f, length);
    }

    /// <summary>Whether the camera is gliding now.</summary>
    public bool Gliding => _glide is not null;

    /// <summary>Where the camera will look once its glide ends (where it looks, when it does not glide).</summary>
    public Vector3 Target => _glide?.To ?? Focus;

    public override void _Ready() => UpdateTransform();

    /// <summary>
    /// The camera keys held now are ignored until they are let go: a key that also opens a screen or runs a command (Q the quest log, E the
    /// editor's Erase tool) does not turn or move the camera as well.
    /// </summary>
    public void IgnoreHeldKeys()
    {
        foreach (var key in CameraKeys.Where(key => Input.IsActionPressed(key)))
        {
            _ignored.Add(key);
        }
    }

    /// <summary>The point of the plane at the focus's height under <paramref name="screen"/>, a point of the viewport; null where the view looks past it.</summary>
    public Vector3? GroundAt(Vector2 screen) => CameraOrbit.GroundAt(this, screen, LookHeight);

    protected virtual float LookHeight => Focus.Y;

    protected virtual void StopPan() { }

    protected virtual Vector2 PanTravel(Vector2 input, float dt) => input * dt;

    protected virtual bool AdvanceLens(float dt, bool moved) => false;

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        var changed = false;
        if (_glide is { } glide) // a glide goes on while a window takes the keys
        {
            var time = glide.Time + dt;
            Focus = glide.From.Lerp(glide.To, StepEasing.Glide(time / glide.Length));
            _glide = time >= glide.Length ? null : glide with { Time = time };
            changed = true;
        }

        if (KeysAreText())
        {
            StopPan();
            if (AdvanceLens(dt, changed) || changed)
            {
                UpdateTransform();
            }

            return;
        }

        var rotate = (Held(CameraActions.RightTurn) ? 1f : 0f) - (Held(CameraActions.LeftTurn) ? 1f : 0f);
        if (rotate != 0f)
        {
            YawDegrees = Mathf.Clamp(YawDegrees + (rotate * RotateSpeedDegrees * dt), -MaxYawDegrees, MaxYawDegrees);
            changed = true;
        }

        var pan = Vector2.Zero;
        if (Held(CameraActions.Forward)) pan.Y += 1;
        if (Held(CameraActions.Back)) pan.Y -= 1;
        if (Held(CameraActions.Left)) pan.X -= 1;
        if (Held(CameraActions.Right)) pan.X += 1;
        var travel = PanTravel(pan.Normalized(), dt);
        if (travel != Vector2.Zero)
        {
            var forward = Vector3.Forward.Rotated(Vector3.Up, Mathf.DegToRad(YawDegrees));
            var right = forward.Cross(Vector3.Up);
            var step = travel * PanSpeed * (Distance / _defaultDistance);
            _glide = null; // the player takes the camera
            Focus += (forward * step.Y) + (right * step.X);
            changed = true;
        }

        if (AdvanceLens(dt, changed) || changed)
        {
            UpdateTransform();
        }
    }

    /// <summary>Places the camera where its focus, distance and turn say: tilted by the distance (<see cref="TiltRange"/>), looking at the focus.</summary>
    protected virtual void UpdateTransform()
    {
        if (!IsInsideTree())
        {
            return;
        }

        CameraOrbit.Look(this, new Vector3(Focus.X, LookHeight, Focus.Z), Tilt, YawDegrees, Distance);
        RaiseMoved();
    }

    protected virtual float Tilt => CameraOrbit.TiltAt(Distance, TiltRange.Near, TiltRange.Far, MaxTiltFromVertical, MinTiltFromVertical);

    protected void RaiseMoved()
    {
        Moved?.Invoke();
        if (IsInsideTree() && Current)
        {
            SceneryBatch.Refresh(GetViewport());
        }
    }

    protected void RaiseZoomed() => Zoomed?.Invoke();

    /// <summary>The keys are not the camera's now: Ctrl is held, a text field is being typed into, or the app blocks them (<see cref="KeysBlocked"/>).</summary>
    private bool KeysAreText() =>
        Input.IsActionPressed(CameraActions.Modifier) // Ctrl+A, Ctrl+S: a command's key, not the camera's
        || KeysBlocked?.Invoke() == true
        || GetViewport().GuiGetFocusOwner() is TextEdit || (GetViewport().GuiGetFocusOwner() is LineEdit field && field.IsEditing());

    private bool Held(string key)
    {
        if (!Input.IsActionPressed(key))
        {
            _ignored.Remove(key);
            return false;
        }

        return !_ignored.Contains(key);
    }
}
