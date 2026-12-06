namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// How far along a walking step a hero is drawn, and how a camera glides (ADR-485): looks only, no rule reads them. A hero's walk speeds up
/// over its first step and slows down over its last, at the steady pace in between; one step alone eases in and out. Each curve starts at 0,
/// ends at 1 and never goes back, and the walk's speed is the same where one step meets the next.
/// </summary>
public static class StepEasing
{
    /// <summary>
    /// The share of the step covered at <paramref name="t"/> (0–1 of its time). <paramref name="first"/>: the walk starts with this step (it
    /// speeds up from standing); <paramref name="last"/>: the walk ends with it (it slows down to standing).
    /// </summary>
    public static float Along(float t, bool first, bool last)
    {
        t = Math.Clamp(t, 0f, 1f);
        return (first, last) switch
        {
            (true, true) => Smooth(t),
            (true, false) => 1f - SlowDown(1f - t), // speeds up from 0 to the steady pace
            (false, true) => SlowDown(t), // from the steady pace to 0
            _ => t,
        };
    }

    /// <summary>The smooth step: still at both ends, fastest (1.5 × the mean) in the middle.</summary>
    public static float Smooth(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>
    /// How far a gliding camera has come at <paramref name="t"/> (0–1 of the glide): a smooth start and a long, soft landing, so a glide reads
    /// as one movement towards the place, not a jump.
    /// </summary>
    public static float Glide(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        var s = Smooth(t);
        return s + ((1f - s) * s * 0.35f * (1f - t)); // a little ahead of the smooth step on the way, landing still
    }

    /// <summary>The hop of a walking hero at <paramref name="t"/> of a step, as a share of its height: up and down once a step.</summary>
    public static float Bob(float t) => MathF.Sin(Math.Clamp(t, 0f, 1f) * MathF.PI);

    /// <summary>
    /// The turn (degrees) from <paramref name="from"/> towards <paramref name="to"/> the short way round, a share <paramref name="t"/> of it.
    /// </summary>
    public static float Turn(float from, float to, float t)
    {
        var delta = ((((to - from) % 360f) + 540f) % 360f) - 180f;
        return from + (delta * Math.Clamp(t, 0f, 1f));
    }

    // Starts at the steady pace (slope 1) and ends still: t + t² − t³, fastest (4⁄3 × the mean) a third of the way.
    private static float SlowDown(float t) => t + (t * t) - (t * t * t);
}
