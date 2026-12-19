namespace EternalWars.Core.Domain.Presentation;

/// <summary>Motion in presentation time. Integrate the pan velocity so a short key press moves the same distance at different frame rates.</summary>
public static class CameraMotion
{
    public static float Pan(float input, ref float velocity, float seconds)
    {
        const float rate = 23f;
        var decay = MathF.Exp(-rate * seconds);
        var travel = (input * seconds) + ((velocity - input) * (1f - decay) / rate);
        velocity = input + ((velocity - input) * decay);
        if (MathF.Abs(velocity - input) < 0.0005f)
        {
            velocity = input;
        }

        return travel;
    }

    /// <summary>A critically damped zoom. Keep speed across wheel notches, dropping it on reversal so the lens never passes its stop.</summary>
    public static float Zoom(float distance, float target, ref float speed, float seconds)
    {
        const float rate = 25f;
        var gap = distance - target;
        if (speed * gap >= 0f)
        {
            speed = 0f;
        }

        var decay = MathF.Exp(-rate * seconds);
        var slope = speed + (rate * gap);
        speed = (speed - (rate * slope * seconds)) * decay;
        var left = (gap + (slope * seconds)) * decay;
        if (MathF.Abs(left) < 0.001f || left * gap <= 0f)
        {
            speed = 0f;
            return target;
        }

        return target + left;
    }

    /// <summary>Keep the map stable over small bumps. At overview distance relief has little influence on framing.</summary>
    public static float Lift(float relief, float distance) =>
        Math.Clamp(relief * 0.28f, 0f, 0.75f) * (1f - StepEasing.Smooth((distance - 8f) / 28f));
}
