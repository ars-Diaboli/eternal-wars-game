using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Generation;

/// <summary>
/// The ceilings of what a template asks of the generator (ADR-527): a template may come from another player, and a count of two billion mines or
/// treasure piles would run the generator out of time or memory. Each ceiling is many times what the shipped templates and zone presets ask for,
/// so a crowded zone still only reports what found no room, and low enough that the work stays bounded on the largest map
/// (<see cref="LargestMapTiles"/>); <see cref="TemplateValidator"/> refuses a template over one.
/// </summary>
public static class TemplateLimits
{
    /// <summary>The tiles of the largest map: <see cref="MapSizes.MaxDimension"/> squared, on two levels.</summary>
    public const int LargestMapTiles = MapSizes.MaxDimension * MapSizes.MaxDimension * 2;

    /// <summary>The heaviest zone weight (the shipped templates use up to 4): a zone's share of the map is its weight over all the weights.</summary>
    public const int MaxZoneSize = 100;

    /// <summary>The most player or neutral towns a zone may ask for (the shipped templates ask for 2): as many as a map has players.</summary>
    public const int MaxTowns = Domain.Game.GameState.MaxPlayers;

    /// <summary>
    /// The most mines of one resource in a zone (the shipped templates ask for 2): seven resources of 16 mines, 4 tiles apart, fill the 2,048
    /// tiles a zone has on the largest map split into <see cref="TemplateValidator.MaxZones"/> zones.
    /// </summary>
    public const int MaxMines = 16;

    /// <summary>The most extra resource piles in a zone (the shipped templates and presets ask for 4).</summary>
    public const int MaxExtraPiles = 64;

    /// <summary>The most treasure bands in a zone (the shipped templates and presets have 2).</summary>
    public const int MaxTreasureBands = 16;

    /// <summary>The highest value of a treasure pile (the shipped templates go to 15,000).</summary>
    public const int MaxTreasureValue = 100_000;

    /// <summary>
    /// The densest treasure band, in piles per <see cref="TreasurePlacer.DensityArea"/> tiles (the shipped templates go to 6): a pile every ten
    /// tiles, more than piles two tiles apart with their guards can take.
    /// </summary>
    public const int MaxTreasureDensity = 50;

    /// <summary>The most piles a band may count: as many as the densest band gives a zone as large as the largest map (13,107).</summary>
    public const int MaxTreasurePiles = MaxTreasureDensity * LargestMapTiles / TreasurePlacer.DensityArea;

    /// <summary>The strongest guard of a connection (the shipped templates go to 9,000).</summary>
    public const int MaxGuardValue = 100_000;

    /// <summary>The zone's counts and values over their ceilings, each as an error named <paramref name="name"/>.</summary>
    internal static void CheckZone(TemplateZone zone, string name, Action<string> error)
    {
        if (zone.Size > MaxZoneSize)
        {
            error($"{name} has a size of {zone.Size}; the most is {MaxZoneSize}.");
        }

        if (zone.PlayerTowns.Max > MaxTowns || zone.NeutralTowns.Max > MaxTowns)
        {
            error($"{name} asks for up to {zone.PlayerTowns.Max} player towns and {zone.NeutralTowns.Max} neutral towns; the most of each is {MaxTowns}.");
        }

        foreach (var (resource, count) in zone.Mines.Where(m => m.Value > MaxMines))
        {
            error($"{name} wants {count} {resource} mines; the most is {MaxMines}.");
        }

        if (zone.ExtraPiles > MaxExtraPiles)
        {
            error($"{name} has {zone.ExtraPiles} extra piles; the most is {MaxExtraPiles}.");
        }

        if (zone.Treasure.Count > MaxTreasureBands)
        {
            error($"{name} has {zone.Treasure.Count} treasure bands; the most is {MaxTreasureBands}.");
        }

        foreach (var band in zone.Treasure.Where(b => b.MaxValue > MaxTreasureValue || b.Count > MaxTreasurePiles || b.Density > MaxTreasureDensity))
        {
            error($"{name} has a treasure band {band.MinValue}–{band.MaxValue} over the ceilings: values up to {MaxTreasureValue}, up to {MaxTreasurePiles} piles or a density up to {MaxTreasureDensity}.");
        }
    }

    /// <summary>The connection's guard over its ceiling, as an error named <paramref name="name"/>.</summary>
    internal static void CheckConnection(TemplateConnection connection, string name, Action<string> error)
    {
        if (connection.GuardValue > MaxGuardValue)
        {
            error($"{name} has a guard value of {connection.GuardValue}; the most is {MaxGuardValue}.");
        }
    }
}
