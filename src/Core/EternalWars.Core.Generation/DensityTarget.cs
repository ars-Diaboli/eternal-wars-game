namespace EternalWars.Core.Generation;

/// <summary>A range a density measure should keep its mean in (<see cref="DensityTarget"/>); <see cref="Max"/> may be unbounded.</summary>
public readonly record struct TargetRange(double Min, double Max)
{
    public bool Contains(double value) => value >= Min && value <= Max;

    public override string ToString() =>
        Min <= 0 ? FormattableString.Invariant($"at most {Max:0.##}")
        : double.IsPositiveInfinity(Max) ? FormattableString.Invariant($"at least {Min:0.##}")
        : FormattableString.Invariant($"{Min:0.##}–{Max:0.##}");
}

/// <summary>One zone's density measure off its target, as <see cref="DensityTarget.Check"/> finds it.</summary>
public sealed record DensityMiss(string Zone, DensityMeasure Measure, double Mean, TargetRange Target)
{
    public override string ToString() => FormattableString.Invariant($"{Zone}: {DensityTarget.Name(Measure)} {Mean:0.##}, the target {Target}");
}

/// <summary>The density measures with a target (<see cref="DensityTarget"/>).</summary>
public enum DensityMeasure
{
    /// <summary>The fillable ground under scenery, in percent (<see cref="ZoneDensity.SceneryShare"/>).</summary>
    Scenery,

    /// <summary>Objects per 100 tiles (<see cref="ZoneDensity.ObjectsPer100"/>).</summary>
    Objects,

    /// <summary>Guards per 100 tiles (<see cref="ZoneDensity.GuardsPer100"/>).</summary>
    Guards,

    /// <summary>The mean walk from an open tile to the nearest object (<see cref="ZoneDensity.MeanWalk"/>).</summary>
    Walk,
}

/// <summary>
/// The density target of the map density plan (ADR-422): what a zone's density measures (<see cref="MapDensity"/>) should average over many
/// maps, by its type and obstacle density. Every zone has a scenery share by its obstacles; start and treasure zones also a number of objects
/// per 100 tiles and a mean walk to the nearest one, and treasure zones with monsters a number of guards per 100 tiles. A junction ("little in
/// it, many ways through") is held to its scenery only. The template editor's Generate many marks a zone off the target and
/// <c>sim maps</c> fails a shipped template off it; user templates may leave it.
/// </summary>
public static class DensityTarget
{
    /// <summary>The fillable ground under scenery, in percent: sparse 25–35, normal 45–60, dense 65–80; none for no obstacles.</summary>
    public static TargetRange? Scenery(ObstacleDensity obstacles) => obstacles switch
    {
        ObstacleDensity.Sparse => new TargetRange(25, 35),
        ObstacleDensity.Normal => new TargetRange(45, 60),
        ObstacleDensity.Dense => new TargetRange(65, 80),
        _ => null,
    };

    /// <summary>Objects per 100 tiles: a start zone 2–4 (sparse) or 3–5, a treasure zone 3–5 (sparse) or 4–7; none for a junction.</summary>
    public static TargetRange? Objects(ZoneType type, ObstacleDensity obstacles) => Kind(type) switch
    {
        ZoneKind.Start => obstacles <= ObstacleDensity.Sparse ? new TargetRange(2, 4) : new TargetRange(3, 5),
        ZoneKind.Treasure => obstacles <= ObstacleDensity.Sparse ? new TargetRange(3, 5) : new TargetRange(4, 7),
        _ => null,
    };

    /// <summary>Guards per 100 tiles of a treasure zone with monsters: 1–2 (sparse) or 1–2.5; none for the other zones.</summary>
    public static TargetRange? Guards(ZoneType type, ObstacleDensity obstacles, MonsterStrength monsters) =>
        Kind(type) == ZoneKind.Treasure && monsters != MonsterStrength.None
            ? obstacles <= ObstacleDensity.Sparse ? new TargetRange(1, 2) : new TargetRange(1, 2.5)
            : null;

    /// <summary>The mean walk to the nearest object of a start or treasure zone: at most 6 tiles (sparse) or 4; none for a junction.</summary>
    public static TargetRange? Walk(ZoneType type, ObstacleDensity obstacles) =>
        Kind(type) == ZoneKind.Other ? null : new TargetRange(0, obstacles <= ObstacleDensity.Sparse ? 6 : 4);

    /// <summary>The target of one measure for a zone; null when the zone has none.</summary>
    public static TargetRange? For(TemplateZone zone, DensityMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return measure switch
        {
            DensityMeasure.Scenery => Scenery(zone.Obstacles),
            DensityMeasure.Objects => Objects(zone.Type, zone.Obstacles),
            DensityMeasure.Guards => Guards(zone.Type, zone.Obstacles, zone.Monsters),
            _ => Walk(zone.Type, zone.Obstacles),
        };
    }

    /// <summary>A measure's mean over the maps; null when no map measured it (a walk where no tile reached an object).</summary>
    public static double? Mean(ZoneDensitySpread zone, DensityMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return measure switch
        {
            DensityMeasure.Scenery => zone.SceneryShare.Mean,
            DensityMeasure.Objects => zone.ObjectsPer100.Mean,
            DensityMeasure.Guards => zone.GuardsPer100.Mean,
            _ => zone.WalkMaps == 0 ? null : zone.MeanWalk.Mean,
        };
    }

    /// <summary>
    /// The template's zones whose means over the maps (<see cref="MapDensity.Spread"/>) are off their target, in the order of
    /// <paramref name="zones"/>; zones of no tiles and the whole map's row are skipped. The whole map's row comes after the zones
    /// (<see cref="MapDensity.SpreadAndTotal"/>) and may share its name with a zone called <see cref="MapDensity.MapName"/>, so only the first row
    /// of a name is checked.
    /// </summary>
    public static IReadOnlyList<DensityMiss> Check(MapTemplate template, IReadOnlyList<ZoneDensitySpread> zones)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(zones);
        var misses = new List<DensityMiss>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var measured in zones.Where(z => z.Tiles.Mean > 0))
        {
            if (!seen.Add(measured.Zone) || template.Zone(measured.Zone) is not { } zone)
            {
                continue;
            }

            foreach (var measure in Enum.GetValues<DensityMeasure>())
            {
                if (For(zone, measure) is { } target && Mean(measured, measure) is { } mean && !target.Contains(Math.Round(mean, 2)))
                {
                    misses.Add(new DensityMiss(zone.Id, measure, mean, target));
                }
            }
        }

        return misses;
    }

    /// <summary>A measure's name in messages.</summary>
    public static string Name(DensityMeasure measure) => measure switch
    {
        DensityMeasure.Scenery => "scenery %",
        DensityMeasure.Objects => "objects per 100 tiles",
        DensityMeasure.Guards => "guards per 100 tiles",
        _ => "mean walk",
    };

    private enum ZoneKind
    {
        Start,
        Treasure,
        Other,
    }

    private static ZoneKind Kind(ZoneType type) => type switch
    {
        ZoneType.PlayerStart or ZoneType.AiStart => ZoneKind.Start,
        ZoneType.Treasure => ZoneKind.Treasure,
        _ => ZoneKind.Other,
    };
}
