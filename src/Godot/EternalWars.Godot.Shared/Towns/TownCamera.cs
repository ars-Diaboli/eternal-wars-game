using EternalWars.Godot.Shared.Cameras;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The town scene's camera (TOWN-14, ADR-302): the layout's hero shot, which the player turns up to <see cref="MaxTurnDegrees"/> either way
/// round the vertical through the plots' middle (<see cref="Turn"/>) and zooms in two steps by narrowing its lens, so it never runs into the
/// scenery (<see cref="Zoom"/>). It eases toward a building (<see cref="FocusOn"/>, or the one <see cref="Advance"/> is told of) and back;
/// at rest it is exactly the hero shot. <see cref="TownScene3D"/> drives it each frame (ADR-456).
/// </summary>
public partial class TownCamera : Camera3D
{
    /// <summary>How far the player may turn the hero shot either way (TOWN-14).</summary>
    public const float MaxTurnDegrees = 25f;

    /// <summary>The camera's distance from a building it eases toward, as a share of the hero shot's.</summary>
    private const float FocusScale = 0.42f;

    /// <summary>How quickly the camera closes on where it is going: about 90 % of the way in 0.45 s.</summary>
    private const float EaseRate = 5f;

    /// <summary>The lens at each zoom step, as a share of the hero shot's field (the tangent of half its angle): the hero shot and two steps in.</summary>
    private static readonly float[] ZoomLenses = [1f, 0.75f, 0.56f];

    private Transform3D _shot = Transform3D.Identity;
    private float _shotFov = 40f;
    private Vector3 _pivot;
    private (Vector3 At, float Turn, float Scale, float Lens) _now;

    /// <summary>The hero shot: where the camera stands at rest.</summary>
    public Transform3D Shot => _shot;

    /// <summary>The point the camera turns round: the plots' middle (or where the hero shot looks, for a layout without plots).</summary>
    public Vector3 Pivot => _pivot;

    /// <summary>How far the player has turned the hero shot, in degrees: + circles the camera to the right, as E turns the adventure map's.</summary>
    public float TurnDegrees { get; private set; }

    /// <summary>The zoom step: 0 is the hero shot, 1 and 2 closer.</summary>
    public int ZoomStep { get; private set; }

    /// <summary>The building the camera eases toward, or rests at, in the scene's space; null for the player's view.</summary>
    public Vector3? Focus { get; set; }

    /// <summary>
    /// A layout's hero shot (in the scene's space) and the point it turns round; <paramref name="clip"/>, when the layout has its own camera,
    /// its near and far planes. The camera goes there at once.
    /// </summary>
    public void Frame(Transform3D shot, float fov, (float Near, float Far)? clip, Vector3 pivot)
    {
        (_shot, _shotFov, _pivot) = (shot, fov, pivot);
        if (clip is var (near, far))
        {
            (Near, Far) = (near, far);
        }

        Reset();
    }

    /// <summary>Back to the hero shot at once: no turn, no zoom, no building.</summary>
    public void Reset()
    {
        (TurnDegrees, ZoomStep, Focus) = (0, 0, null);
        _now = (_pivot, 0, 1, 1);
        Place();
    }

    /// <summary>Turns the view by <paramref name="degrees"/> (+ circles the camera to the right), within <see cref="MaxTurnDegrees"/> of the hero shot.</summary>
    public void Turn(float degrees) => TurnDegrees = Mathf.Clamp(TurnDegrees + degrees, -MaxTurnDegrees, MaxTurnDegrees);

    /// <summary>Zooms <paramref name="steps"/> steps in (+) or out (−), between the hero shot and two steps in.</summary>
    public void Zoom(int steps) => ZoomStep = Math.Clamp(ZoomStep + steps, 0, ZoomLenses.Length - 1);

    /// <summary>
    /// Eases the camera <paramref name="delta"/> seconds on toward <paramref name="building"/> (a building the scene shows being built, in the
    /// scene's space), else toward <see cref="Focus"/>, else the player's view; false when it was there already and did not move.
    /// </summary>
    public bool Advance(double delta, Vector3? building)
    {
        (Vector3 At, float Turn, float Scale, float Lens) goal =
            (building ?? Focus) is { } at ? (at, TurnDegrees, FocusScale, 1f) : (_pivot, TurnDegrees, 1f, ZoomLenses[ZoomStep]);
        if (_now == goal)
        {
            return false;
        }

        if (_now.At.DistanceSquaredTo(goal.At) < 1e-4f && Mathf.Abs(_now.Turn - goal.Turn) < 0.01f && Mathf.Abs(_now.Scale - goal.Scale) < 1e-4f
            && Mathf.Abs(_now.Lens - goal.Lens) < 1e-4f)
        {
            _now = goal; // close enough: settle exactly (at rest the hero shot is the hero shot)
        }
        else
        {
            var t = CameraOrbit.Ease(EaseRate, delta);
            _now = (_now.At.Lerp(goal.At, t), Mathf.Lerp(_now.Turn, goal.Turn, t), Mathf.Lerp(_now.Scale, goal.Scale, t),
                Mathf.Lerp(_now.Lens, goal.Lens, t));
        }

        Place();
        return true;
    }

    /// <summary>
    /// The camera where it is now: the hero shot turned by <c>_now.Turn</c> round the vertical through the pivot (which stays where it is on
    /// the screen), moved to <c>_now.At</c> from <c>_now.Scale</c> of its distance, its lens narrowed to <c>_now.Lens</c>. The hero shot's own
    /// direction is kept, so at rest it is the hero shot exactly.
    /// </summary>
    private void Place()
    {
        var turn = CameraOrbit.Turn(_now.Turn);
        Transform = new Transform3D(turn * _shot.Basis, _now.At + (turn * (_shot.Origin - _pivot) * _now.Scale));
        Fov = Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(_shotFov) / 2) * _now.Lens));
    }
}
