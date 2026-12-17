namespace EternalWars.Core.Domain.Presentation;

/// <summary>Light reaching the surface after the week and the explored air have blended (ADR-621).
/// The sun's apparent diameter in degrees controls how quickly shadows soften away from their source.</summary>
public readonly record struct MapLighting(
    Rgb Sun, float SunEnergy, Rgb Sky, float SkyEnergy, float SunDiameter, Rgb Haze, float HazeStrength)
{
    public static MapLighting For(WeekLight light, AirMix air, bool surfaceEffects)
    {
        if (!surfaceEffects)
        {
            return new(light.Sun, light.SunEnergy, light.Ambient, light.AmbientEnergy, 0f, default, 0f);
        }

        // At low sun, separate warm direct light from the cool sky seen under trees and eaves.
        // A zone with a fixed look keeps its palette even as the sun moves across the sky.
        var low = Math.Clamp((55f - light.SunElevation) / 31f, 0f, 1f) * air.Weekly;
        var cloud = Math.Clamp((air.Clouds - 0.2f) / 0.35f, 0f, 1f);
        var warmth = low * (1f - (0.65f * air.Strength));
        var sun = light.Sun.Towards(new Rgb(1f, 0.72f, 0.43f), 0.42f * warmth * (1f - light.Dusk));
        var sky = light.Ambient.Towards(new Rgb(0.55f, 0.69f, 0.98f), (0.28f + (0.22f * low)) * (1f - (0.6f * air.Strength)));
        var direct = light.SunEnergy * (1f + (0.14f * warmth) - (0.21f * cloud));
        var diffuse = light.AmbientEnergy * (1.13f + (0.28f * low) + (0.24f * cloud));

        var horizon = new Rgb(0.99f, 0.67f, 0.46f).Towards(new Rgb(0.67f, 0.46f, 0.72f), light.Dusk);
        var haze = new Rgb(0.52f, 0.69f, 0.88f).Towards(horizon, low).Towards(air.Tint, 0.55f * air.Strength);
        // This is a second, distant contribution over the valley mist. Limit it to 5% even in a storm.
        var density = 0.016f + (0.025f * light.Mist) + (0.008f * low);
        return new(sun, direct, sky, diffuse, 1.15f + (0.45f * low) + (1.3f * cloud), haze, density);
    }
}
