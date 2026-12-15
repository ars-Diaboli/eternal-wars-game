using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>A loop of ambient sound under the adventure map (ADR-486), mixed by the ground the camera looks at.</summary>
public enum AmbienceBed
{
    /// <summary>Open meadow by day: birdsong over a soft breeze.</summary>
    Meadow,

    /// <summary>Under trees: leaves, a woodpecker, deeper birds.</summary>
    Forest,

    /// <summary>Wind over high, bare or cold ground.</summary>
    Wind,

    /// <summary>Waves on a shore.</summary>
    Surf,

    /// <summary>Frogs and insects over wet ground.</summary>
    Marsh,

    /// <summary>Rumble and crackle over lava.</summary>
    Embers,

    /// <summary>Drips and a low hum underground.</summary>
    Cave,

    /// <summary>Crickets at dusk (it takes over from the birds as evening comes).</summary>
    Crickets,
}

/// <summary>
/// How loud each ambient loop plays (0–1) for the ground the camera looks at (ADR-486): each terrain feeds one or two loops, by its share; the
/// birds give way to crickets as the week's dusk comes (<see cref="WeekLight.Dusk"/>); the underground hears its cave. Looks (sounds) only.
/// </summary>
public static class Ambience
{
    public static IReadOnlyDictionary<AmbienceBed, float> Mix(TerrainMix mix, float dusk, AirMix air)
    {
        var beds = Mix(mix, dusk).ToDictionary();
        beds[AmbienceBed.Wind] = Math.Max(beds.GetValueOrDefault(AmbienceBed.Wind), Math.Max(0f, air.Wind - 1f) * 0.42f);
        beds[AmbienceBed.Embers] = Math.Max(beds.GetValueOrDefault(AmbienceBed.Embers), air.Fire * 0.7f);
        foreach (var bed in beds.Keys.ToArray())
        {
            beds[bed] = Math.Clamp(beds[bed] * air.Sound, 0f, 1f);
        }

        return beds;
    }

    /// <summary>The loudness of every loop for <paramref name="mix"/> at <paramref name="dusk"/> (0 day … 1 evening).</summary>
    public static IReadOnlyDictionary<AmbienceBed, float> Mix(TerrainMix mix, float dusk)
    {
        var beds = Enum.GetValues<AmbienceBed>().ToDictionary(b => b, _ => 0f);
        if (mix.Level > 0)
        {
            beds[AmbienceBed.Cave] = 1f;
            beds[AmbienceBed.Embers] = Math.Clamp(mix[TerrainType.Lava] * 1.5f, 0f, 1f);
            return beds;
        }

        foreach (var (terrain, share) in mix.Shares)
        {
            foreach (var (bed, weight) in BedsOf(terrain))
            {
                beds[bed] += share * weight;
            }
        }

        dusk = Math.Clamp(dusk, 0f, 1f);
        var birds = beds[AmbienceBed.Meadow];
        beds[AmbienceBed.Meadow] = birds * (1f - dusk);
        beds[AmbienceBed.Crickets] = (birds + (beds[AmbienceBed.Forest] * 0.5f)) * dusk;
        beds[AmbienceBed.Forest] *= 1f - (dusk * 0.5f);
        foreach (var bed in beds.Keys.ToList())
        {
            beds[bed] = Math.Clamp(beds[bed] * 1.4f, 0f, 1f); // a ground half of one kind already sounds of it
        }

        return beds;
    }

    /// <summary>The loops a terrain feeds and how much.</summary>
    public static IReadOnlyList<(AmbienceBed Bed, float Weight)> BedsOf(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass or TerrainType.Dirt => [(AmbienceBed.Meadow, 1f)],
        TerrainType.Rough => [(AmbienceBed.Meadow, 0.6f), (AmbienceBed.Wind, 0.4f)],
        TerrainType.ForestFloor => [(AmbienceBed.Forest, 1f)],
        TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Rock or TerrainType.StoneCircles => [(AmbienceBed.Wind, 1f)],
        TerrainType.Snow or TerrainType.Ice or TerrainType.Tundra => [(AmbienceBed.Wind, 1f)],
        TerrainType.Sand or TerrainType.Wasteland => [(AmbienceBed.Wind, 0.7f)],
        TerrainType.Beach or TerrainType.Water or TerrainType.ShallowWater => [(AmbienceBed.Surf, 1f)],
        TerrainType.Swamp => [(AmbienceBed.Marsh, 1f)],
        TerrainType.Lava => [(AmbienceBed.Embers, 1f)],
        TerrainType.CursedLands => [(AmbienceBed.Wind, 0.6f), (AmbienceBed.Marsh, 0.2f)],
        TerrainType.CoalMine => [(AmbienceBed.Wind, 0.4f), (AmbienceBed.Embers, 0.2f)],
        TerrainType.Subterranean => [(AmbienceBed.Cave, 1f)],
        _ => [],
    };
}
