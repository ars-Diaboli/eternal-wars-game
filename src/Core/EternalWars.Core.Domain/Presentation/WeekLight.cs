using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The adventure map's light over a week (ADR-489): day 1 is dawn, days 2–5 full day, day 6 the golden afternoon and day 7 dusk; looks only,
/// no rule reads it. The surface takes it; the underground keeps its own steady light (<see cref="Underground"/>).
/// </summary>
/// <param name="SunElevation">The sun's height over the horizon, in degrees.</param>
/// <param name="SunAzimuth">Where the sun stands round the vertical, in degrees (the map's usual light is −35°).</param>
/// <param name="Sun">The sun's colour, linear RGB 0–1.</param>
/// <param name="SunEnergy">The sun's strength (1 = the plain day).</param>
/// <param name="Ambient">The colour of the light from the sky, linear RGB 0–1.</param>
/// <param name="AmbientEnergy">The sky light's strength.</param>
/// <param name="Dusk">0–1: how much of evening the day has (fireflies, mist, warm haze come with it).</param>
/// <param name="Mist">0–1: how much low mist lies in the valleys (dawn and dusk).</param>
public sealed record WeekLight(
    float SunElevation, float SunAzimuth, Rgb Sun, float SunEnergy, Rgb Ambient, float AmbientEnergy, float Dusk, float Mist)
{
    /// <summary>The plain day: the light the map had before the week's light (ADR-489), days 2–5.</summary>
    public static WeekLight Day { get; } = new(55f, -35f, new(1f, 0.97f, 0.92f), 1f, new(0.62f, 0.68f, 0.78f), 1f, 0f, 0f);

    /// <summary>The underground's light: the plain day's, whatever the day.</summary>
    public static WeekLight Underground => Day;

    /// <summary>The light of <paramref name="date"/>'s day of the week.</summary>
    public static WeekLight Of(GameDate date) => OfDay(date.Day);

    /// <summary>The light of day <paramref name="day"/> of the week (1–7; others are brought into it).</summary>
    public static WeekLight OfDay(int day)
    {
        var index = (((day - 1) % GameDate.DaysPerWeek) + GameDate.DaysPerWeek) % GameDate.DaysPerWeek;
        return Light(index);
    }

    private static WeekLight Light(int index) => index switch
    {
        0 => new(32f, -80f, new(1f, 0.84f, 0.74f), 0.95f, new(0.64f, 0.63f, 0.78f), 0.95f, 0.15f, 0.7f), // dawn: low in the east, rose, misty
        1 => new(42f, -55f, new(1f, 0.93f, 0.84f), 0.95f, new(0.62f, 0.67f, 0.78f), 1f, 0f, 0.2f), // morning
        5 => new(34f, 10f, new(1f, 0.85f, 0.6f), 0.95f, new(0.7f, 0.66f, 0.62f), 0.95f, 0.3f, 0.1f), // golden afternoon
        6 => new(24f, 35f, new(1f, 0.66f, 0.46f), 0.85f, new(0.55f, 0.5f, 0.72f), 0.85f, 1f, 0.6f), // dusk: low in the west, orange, violet sky
        _ => Day,
    };

    /// <summary>The light a share <paramref name="t"/> of the way from this one to <paramref name="other"/> (a change of day eases over).</summary>
    public WeekLight Towards(WeekLight other, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new(
            Lerp(SunElevation, other.SunElevation, t), Lerp(SunAzimuth, other.SunAzimuth, t), Sun.Towards(other.Sun, t), Lerp(SunEnergy, other.SunEnergy, t),
            Ambient.Towards(other.Ambient, t), Lerp(AmbientEnergy, other.AmbientEnergy, t), Lerp(Dusk, other.Dusk, t), Lerp(Mist, other.Mist, t));
    }

    private static float Lerp(float a, float b, float t) => a + ((b - a) * t);
}

/// <summary>A colour as three channels 0–1 (linear), engine-free.</summary>
public readonly record struct Rgb(float R, float G, float B)
{
    public static Rgb White { get; } = new(1f, 1f, 1f);

    /// <summary>The colour a share <paramref name="t"/> of the way to <paramref name="other"/>.</summary>
    public Rgb Towards(Rgb other, float t) => new(R + ((other.R - R) * t), G + ((other.G - G) * t), B + ((other.B - B) * t));

    /// <summary>The colour scaled by <paramref name="k"/>.</summary>
    public Rgb Times(float k) => new(R * k, G * k, B * k);

    /// <summary>The sum of two colours.</summary>
    public Rgb Plus(Rgb other) => new(R + other.R, G + other.G, B + other.B);
}
