using Godot;

namespace EternalWars.Godot.Shared.Cameras;

/// <summary>
/// Strategy camera (ADR-022): tilted 15–30° from vertical, rotatable ±45° around the vertical axis, zoomable from 6 to 40 m. Zooming in tilts
/// towards 30° for a more cinematic view; zooming out looks more top-down. WASD pans relative to the current rotation, Q/E rotate, a notch of
/// the mouse wheel moves it <see cref="ZoomStep"/> closer or farther (<see cref="MapCamera"/>).
/// </summary>
public partial class StrategyCamera : MapCamera
{
    public StrategyCamera() => (MinDistance, MaxDistance) = (6f, 40f);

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
        if (@event is InputEventMouseButton { Pressed: true } wheel)
        {
            var zoom = wheel.ButtonIndex switch
            {
                MouseButton.WheelUp => -ZoomStep,
                MouseButton.WheelDown => ZoomStep,
                _ => 0f,
            };

            if (zoom != 0f)
            {
                Zoom(zoom > 0 ? -1 : 1);
            }
        }
    }

    /// <summary>Zooms in by <paramref name="notches"/> of the wheel (out when negative): the minimap's zoom buttons (ADR-309).</summary>
    public void Zoom(int notches)
    {
        var distance = Mathf.Clamp(Distance - (notches * ZoomStep), MinDistance, MaxDistance);
        if (distance == Distance)
        {
            return;
        }

        Distance = distance;
        UpdateTransform();
        RaiseZoomed();
    }
}
