namespace EternalWars.Core.Domain.Map;

/// <summary>Visual and sound settings for a painted region or generated zone (ADR-574).</summary>
public sealed record ZoneAtmosphere(
    AtmospherePreset Preset = AtmospherePreset.Automatic,
    int Intensity = 100,
    int Blend = 6,
    bool FollowWeek = true,
    int Variation = 15,
    int Wind = 50,
    bool Particles = true,
    bool Sound = true)
{
    public bool Valid() => Enum.IsDefined(Preset) && Intensity is >= 0 and <= 100 && Blend is >= 1 and <= 12
        && Variation is >= 0 and <= 100 && Wind is >= 0 and <= 100;
}

public enum AtmospherePreset
{
    Automatic,
    Weekly,
    Dawn,
    Morning,
    Midday,
    Overcast,
    GoldenHour,
    Dusk,
    ApproachingStorm,
    GothicGloom,
    VolcanicTwilight,
    Ashfall,
    Eruption,
    CrystalDaylight,
    SilentSnowfall,
    PolarTwilight,
    SpectralMist,
    BloodTwilight,
    EternalEclipse,
    ColdCavern,
    Bioluminescence,
    DeepDarkness,
    IndustrialHaze,
    BlackDust,
    SmolderingDepths,
    PoisonousHaze,
    MistyMarsh,
    WillOWisps,
    ScorchingSun,
    Sandstorm,
    CopperSunset,
    AutumnChill,
    FrozenWinds,
    NorthernLights,
    SunlitCanopy,
    AncientWoodland,
    EnchantedTwilight,
    ClearCoast,
    SeaMist,
    StormySea,
}
