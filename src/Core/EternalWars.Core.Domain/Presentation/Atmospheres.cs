using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using static EternalWars.Core.Domain.Map.AtmospherePreset;

namespace EternalWars.Core.Domain.Presentation;

public enum AirParticle
{
    None, Pollen, Motes, Ash, Sparks, Rain, Snow, Dust, Leaves,
}

/// <summary>Linear presentation channels. Weighted blends carry no mutable gameplay state (ADR-574).</summary>
public readonly record struct AirMix(
    Rgb Tint, float Brightness, float Mist, float Clouds, float Wind, float Wet, float Evening,
    float Strength, float Weekly, float Variation, float Sound, float Particles, float Fire, float Flakes, float Rain, float Specks, Rgb SpeckColor)
{
    public AirMix Towards(AirMix b, float t)
    {
        float Mix(float a, float target) => a + ((target - a) * t);
        return new AirMix(Tint.Towards(b.Tint, t), Mix(Brightness, b.Brightness), Mix(Mist, b.Mist),
            Mix(Clouds, b.Clouds), Mix(Wind, b.Wind), Mix(Wet, b.Wet), Mix(Evening, b.Evening),
            Mix(Strength, b.Strength), Mix(Weekly, b.Weekly), Mix(Variation, b.Variation), Mix(Sound, b.Sound), Mix(Particles, b.Particles), Mix(Fire, b.Fire),
            Mix(Flakes, b.Flakes), Mix(Rain, b.Rain), Mix(Specks, b.Specks), SpeckColor.Towards(b.SpeckColor, t));
    }

    public WeekLight Illuminate(WeekLight week, float breeze)
    {
        var basis = WeekLight.Day.Towards(week, Weekly);
        var shade = Math.Max(0.65f, Brightness) * (1f + (0.09f * Variation * breeze));
        var ambient = new Rgb(Math.Max(0.55f, Tint.R), Math.Max(0.55f, Tint.G), Math.Max(0.6f, Tint.B));
        return basis with
        {
            SunElevation = week.SunElevation, SunAzimuth = week.SunAzimuth,
            Sun = basis.Sun.Towards(Tint, Strength * (0.78f - (Weekly * 0.19f))),
            SunEnergy = basis.SunEnergy * shade,
            Ambient = basis.Ambient.Towards(ambient, 0.46f * Strength),
            AmbientEnergy = basis.AmbientEnergy * (0.55f + (0.45f * shade)),
            Mist = Mist + ((1f - Mist) * basis.Mist * (1f - (0.38f * Strength))),
            Dusk = Evening + ((1f - Evening) * basis.Dusk),
        };
    }
}

public static class Atmospheres
{
    public static string CaptionKey(AtmospherePreset preset) => "air.look." + preset.ToString().ToLowerInvariant();

    private static readonly AtmospherePreset[] Regular = [Dawn, Morning, Midday, Overcast, GoldenHour, Dusk, ApproachingStorm, GothicGloom];
    private static readonly ZoneAtmosphere Default = new();
    public static readonly AirMix Neutral = new(Rgb.White, 1, 0, 0.2f, 1, 0, 0, 0, 1, 0, 1, 1, 0, 0, 0, 0, Rgb.White);

    private static readonly IReadOnlyList<AtmospherePreset>[] Palettes = Enum.GetValues<TerrainType>().Select(Choices).ToArray();

    public static IReadOnlyList<AtmospherePreset> Palette(TerrainType terrain) => Palettes[(int)terrain];

    private static IReadOnlyList<AtmospherePreset> Choices(TerrainType terrain) => terrain switch
    {
        TerrainType.Lava => [VolcanicTwilight, Ashfall, Eruption],
        TerrainType.Ice or TerrainType.Snow => [CrystalDaylight, SilentSnowfall, PolarTwilight],
        TerrainType.CursedLands => [SpectralMist, BloodTwilight, EternalEclipse],
        TerrainType.Subterranean => [ColdCavern, Bioluminescence, DeepDarkness],
        TerrainType.CoalMine => [IndustrialHaze, BlackDust, SmolderingDepths],
        TerrainType.Swamp => [MistyMarsh, PoisonousHaze, WillOWisps],
        TerrainType.Sand or TerrainType.Wasteland => [ScorchingSun, Sandstorm, CopperSunset],
        TerrainType.Tundra or TerrainType.StoneCircles => [AutumnChill, FrozenWinds, NorthernLights],
        TerrainType.ForestFloor => [SunlitCanopy, AncientWoodland, EnchantedTwilight],
        TerrainType.Water or TerrainType.Beach or TerrainType.ShallowWater => [ClearCoast, SeaMist, StormySea],
        _ => Regular,
    };

    private readonly record struct Look(int Tint, int Light, int Fog, int Clouds, int Wind, AirParticle Kind, int Amount, int Wet, int Evening);

    private static Look Style(AtmospherePreset preset) => preset switch
    {
        Automatic => new(0xffffff, 100, 0, 20, 100, AirParticle.None, 0, 0, 0),
        Weekly => new(0xffffff, 100, 0, 20, 100, AirParticle.None, 0, 0, 0),
        Dawn => new(0xffc89e, 105, 63, 13, 40, AirParticle.Pollen, 28, 40, 14),
        Morning => new(0xffe2bd, 111, 22, 17, 75, AirParticle.Pollen, 18, 20, 0),
        Midday => new(0xfff4da, 128, 3, 10, 92, AirParticle.Pollen, 12, 0, 0),
        Overcast => new(0xa6bbce, 79, 48, 36, 110, AirParticle.Rain, 12, 36, 2),
        GoldenHour => new(0xffad58, 110, 17, 16, 70, AirParticle.Pollen, 40, 0, 34),
        Dusk => new(0xef8594, 79, 45, 12, 40, AirParticle.Motes, 36, 12, 100),
        ApproachingStorm => new(0x83899d, 64, 58, 55, 185, AirParticle.Rain, 85, 85, 32),
        GothicGloom => new(0x8282a5, 67, 72, 42, 60, AirParticle.Ash, 18, 46, 58),
        VolcanicTwilight => new(0xff7040, 78, 28, 18, 76, AirParticle.Sparks, 45, 0, 75),
        Ashfall => new(0xc58670, 71, 60, 39, 150, AirParticle.Ash, 88, 0, 40),
        Eruption => new(0xff4815, 106, 40, 40, 175, AirParticle.Sparks, 100, 0, 50),
        CrystalDaylight => new(0xbdedff, 132, 19, 13, 98, AirParticle.Snow, 17, 40, 0),
        SilentSnowfall => new(0xa2bfd7, 91, 61, 24, 48, AirParticle.Snow, 96, 36, 0),
        PolarTwilight => new(0x617bdf, 73, 43, 12, 103, AirParticle.Snow, 24, 50, 86),
        SpectralMist => new(0x83c5ac, 66, 91, 30, 52, AirParticle.Motes, 57, 29, 90),
        BloodTwilight => new(0xdc5264, 67, 48, 26, 75, AirParticle.Ash, 35, 0, 100),
        EternalEclipse => new(0x694a89, 57, 55, 45, 25, AirParticle.Motes, 24, 10, 100),
        ColdCavern => new(0x80a4c7, 69, 47, 0, 10, AirParticle.Dust, 16, 72, 20),
        Bioluminescence => new(0x4bdbca, 68, 68, 0, 12, AirParticle.Motes, 82, 66, 62),
        DeepDarkness => new(0x716698, 49, 26, 0, 5, AirParticle.Dust, 12, 15, 90),
        IndustrialHaze => new(0xb49a7e, 75, 78, 46, 96, AirParticle.Ash, 48, 20, 12),
        BlackDust => new(0x897e78, 68, 55, 45, 156, AirParticle.Ash, 96, 0, 34),
        SmolderingDepths => new(0xf47b3c, 74, 40, 30, 60, AirParticle.Sparks, 55, 0, 64),
        PoisonousHaze => new(0xa1bc54, 82, 86, 31, 33, AirParticle.Motes, 24, 80, 13),
        MistyMarsh => new(0x8bae94, 81, 92, 28, 26, AirParticle.Pollen, 19, 85, 36),
        WillOWisps => new(0x69b8bf, 63, 70, 14, 29, AirParticle.Motes, 90, 75, 100),
        ScorchingSun => new(0xffcd73, 139, 6, 6, 75, AirParticle.Dust, 28, 0, 0),
        Sandstorm => new(0xd2914b, 80, 88, 47, 194, AirParticle.Dust, 100, 0, 14),
        CopperSunset => new(0xfe8346, 87, 36, 18, 59, AirParticle.Dust, 40, 0, 90),
        AutumnChill => new(0xe7ac83, 90, 33, 23, 93, AirParticle.Leaves, 41, 16, 12),
        FrozenWinds => new(0x90bfe4, 96, 50, 36, 188, AirParticle.Snow, 61, 40, 0),
        NorthernLights => new(0x619ebb, 67, 32, 10, 75, AirParticle.Motes, 48, 22, 88),
        SunlitCanopy => new(0xd8ef95, 109, 30, 28, 88, AirParticle.Pollen, 46, 22, 0),
        AncientWoodland => new(0x799577, 76, 63, 42, 52, AirParticle.Leaves, 54, 49, 27),
        EnchantedTwilight => new(0x8679d7, 73, 68, 16, 25, AirParticle.Motes, 87, 39, 100),
        ClearCoast => new(0xa3d8e5, 116, 11, 15, 96, AirParticle.Pollen, 8, 50, 0),
        SeaMist => new(0xa7c3ca, 89, 94, 27, 80, AirParticle.Rain, 13, 55, 4),
        StormySea => new(0x7488a1, 63, 67, 55, 195, AirParticle.Rain, 98, 99, 25),

        _ => throw new ArgumentOutOfRangeException(nameof(preset)),
    };

    public static AirMix For(TerrainType terrain, ZoneAtmosphere? zone)
    {
        var settings = zone ?? Default;
        var choices = Palette(terrain);
        var preset = settings.Preset == Automatic ? (choices == Regular ? Weekly : choices[0]) : settings.Preset;
        var look = Style(preset);
        var tint = new Rgb((look.Tint >> 16) / 255f, ((look.Tint >> 8) & 255) / 255f, (look.Tint & 255) / 255f);
        var amount = settings.Particles ? look.Amount / 100f : 0f;
        var speck = look.Kind switch
        {
            AirParticle.Ash => new Rgb(0.26f, 0.24f, 0.22f),
            AirParticle.Leaves => new Rgb(0.84f, 0.38f, 0.06f),
            AirParticle.Dust => new Rgb(0.72f, 0.48f, 0.23f),
            AirParticle.Pollen => new Rgb(1f, 0.86f, 0.49f),
            _ => tint.Times(2f),
        };
        var air = new AirMix(tint, look.Light / 100f, look.Fog / 100f, look.Clouds / 100f,
            look.Wind * settings.Wind / 5000f, look.Wet / 100f, look.Evening / 100f, preset == Weekly ? 0f : 1f, settings.FollowWeek ? 1f : 0f,
            zone is null && preset == Weekly ? 0f : settings.Variation / 100f, settings.Sound ? 1f : 0f, settings.Particles ? 1f : 0f, look.Kind == AirParticle.Sparks ? amount : 0,
            look.Kind == AirParticle.Snow ? amount : 0, look.Kind == AirParticle.Rain ? amount : 0,
            look.Kind is AirParticle.Motes or AirParticle.Ash or AirParticle.Dust or AirParticle.Leaves or AirParticle.Pollen ? amount : 0, speck);
        return Neutral.Towards(air, settings.Intensity / 100f);
    }

    // A compact smooth kernel per tile, normalized for brush width. Unknown ground has zero influence.
    public static AirMix Around(AdventureMap map, int level, float x, float y, Func<MapPosition, bool> known)
    {
        var mix = Neutral;
        var sum = 0f;
        for (var j = Math.Max(0, (int)y - 7); j <= Math.Min(map.Height - 1, (int)y + 7); j++)
        {
            for (var i = Math.Max(0, (int)x - 7); i <= Math.Min(map.Width - 1, (int)x + 7); i++)
            {
                var cell = new MapPosition(i, j, level);
                if (!known(cell))
                {
                    continue;
                }

                var zone = map.GetAtmosphere(cell);
                var radius = 0.75f + ((zone ?? Default).Blend * 0.5f);
                var sq = radius * radius;
                var w = 1f - ((((x - i) * (x - i)) + ((y - j) * (y - j))) / sq);
                if (w > 0)
                {
                    var weight = w * w / sq;
                    sum += weight;
                    mix = mix.Towards(For(map.GetTerrain(cell), zone), weight / sum);
                }
            }
        }

        return mix;
    }
}
