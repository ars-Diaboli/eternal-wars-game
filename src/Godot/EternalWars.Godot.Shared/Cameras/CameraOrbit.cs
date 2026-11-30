using Godot;

namespace EternalWars.Godot.Shared.Cameras;

/// <summary>
/// The camera math the game's cameras share (ADR-456): a camera circling a point of the ground, tilted from the vertical and turned round it
/// (the adventure map's, the editor's, the battle's), the turn of a view round the vertical (the town's hero shot), the ground under a
/// point of the screen, and the easing of a camera toward where it is going.
/// </summary>
public static class CameraOrbit
{
    /// <summary>The turn of <paramref name="yawDegrees"/> round the vertical: + circles a camera to the right, as E turns the adventure map's.</summary>
    public static Basis Turn(float yawDegrees) => new(Vector3.Up, Mathf.DegToRad(yawDegrees));

    /// <summary>
    /// Where a camera stands from the point it looks at: <paramref name="distance"/> away, <paramref name="tiltDegrees"/> from the vertical
    /// toward the viewer (+Z), turned <paramref name="yawDegrees"/> round the vertical.
    /// </summary>
    public static Vector3 Offset(float tiltDegrees, float yawDegrees, float distance)
    {
        var tilt = Mathf.DegToRad(tiltDegrees);
        return new Vector3(0, Mathf.Cos(tilt), Mathf.Sin(tilt)).Rotated(Vector3.Up, Mathf.DegToRad(yawDegrees)) * distance;
    }

    /// <summary>Puts <paramref name="camera"/> at <see cref="Offset"/> from <paramref name="focus"/>, looking at it, the vertical up.</summary>
    public static void Look(Camera3D camera, Vector3 focus, float tiltDegrees, float yawDegrees, float distance) =>
        camera.LookAtFromPosition(focus + Offset(tiltDegrees, yawDegrees, distance), focus, Vector3.Up);

    /// <summary>
    /// The tilt from the vertical at <paramref name="distance"/>: <paramref name="nearTilt"/> at <paramref name="near"/> and closer,
    /// <paramref name="farTilt"/> at <paramref name="far"/> and farther, in between in proportion (close is more cinematic, far more top-down).
    /// </summary>
    public static float TiltAt(float distance, float near, float far, float nearTilt, float farTilt) =>
        Mathf.Lerp(nearTilt, farTilt, Mathf.Clamp((distance - near) / (far - near), 0f, 1f));

    /// <summary>
    /// The point of the level plane at <paramref name="height"/> under <paramref name="screen"/> (a point of the viewport), as
    /// <paramref name="camera"/> sees it; null where its ray does not come down to it.
    /// </summary>
    public static Vector3? GroundAt(Camera3D camera, Vector2 screen, float height)
    {
        var origin = camera.ProjectRayOrigin(screen);
        var direction = camera.ProjectRayNormal(screen);
        if (direction.Y >= -1e-3f)
        {
            return null;
        }

        return origin + (direction * ((height - origin.Y) / direction.Y));
    }

    /// <summary>
    /// How much of the way to its goal an easing camera goes in <paramref name="delta"/> seconds at <paramref name="rate"/>: the same share of
    /// what is left each moment, so it slows as it arrives (a rate of 5 goes about 90 % of the way in 0.45 s).
    /// </summary>
    public static float Ease(float rate, double delta) => 1f - Mathf.Exp(-rate * (float)delta);
}
