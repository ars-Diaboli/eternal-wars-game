using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// The ground families scenery art is drawn for (ADR-429; the families of the environment prompts): a piece of scenery takes the family
/// of the ground most of its blocked cells lie on, and its model is <c>scenery_&lt;kind&gt;_&lt;size&gt;_&lt;family&gt;</c>. A row drawn
/// for some families only shows, on other ground, the nearest family drawn (<see cref="Order"/>). Drawing only.
/// </summary>
public static class SceneryFamilies
{
    public const string Green = "green";
    public const string Cold = "cold";
    public const string Dry = "dry";
    public const string Wet = "wet";
    public const string Dead = "dead";
    public const string Fire = "fire";
    public const string Deep = "deep";
    public const string Rock = "rock";

    /// <summary>Every family, in the prompts' order.</summary>
    public static IReadOnlyList<string> All { get; } = [Green, Cold, Dry, Wet, Dead, Fire, Deep, Rock];

    /// <summary>For each family the ones whose look is nearest, nearest first.</summary>
    private static readonly Dictionary<string, string[]> Nearest = new()
    {
        [Green] = [Rock, Dry, Wet],
        [Cold] = [Rock, Deep, Green],
        [Dry] = [Rock, Green, Fire],
        [Wet] = [Green, Dead, Deep],
        [Dead] = [Deep, Wet, Rock],
        [Fire] = [Dry, Rock, Dead],
        [Deep] = [Rock, Dead, Cold],
        [Rock] = [Deep, Green, Dry],
    };

    /// <summary>The family of one ground.</summary>
    public static string Of(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass or TerrainType.Dirt or TerrainType.ForestFloor or TerrainType.Highlands => Green,
        TerrainType.Snow or TerrainType.Ice or TerrainType.Tundra or TerrainType.StoneCircles => Cold,
        TerrainType.Rough or TerrainType.Wasteland or TerrainType.Sand or TerrainType.Beach => Dry,
        TerrainType.Swamp or TerrainType.ShallowWater or TerrainType.Water => Wet,
        TerrainType.CursedLands => Dead,
        TerrainType.Lava => Fire,
        TerrainType.Subterranean => Deep,
        _ => Rock,
    };

    /// <summary>
    /// The family of a piece of <paramref name="footprint"/> at <paramref name="position"/>: the one most of its blocked cells' ground is in
    /// (a tie goes to the cell nearest the top left); cells off the map do not count.
    /// </summary>
    public static string Of(AdventureMap map, MapPosition position, Footprint footprint)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(footprint);
        var counts = new Dictionary<string, int>();
        string? best = null;
        foreach (var (dx, dy, cell) in footprint.OccupiedCells)
        {
            var at = position.Offset(dx, dy);
            if (cell != FootprintCell.Blocked || !map.Contains(at))
            {
                continue;
            }

            var family = Of(map.GetTerrain(at));
            counts[family] = counts.GetValueOrDefault(family) + 1;
            if (best is null || counts[family] > counts[best])
            {
                best = family;
            }
        }

        return best ?? (map.Contains(position) ? Of(map.GetTerrain(position)) : Green);
    }

    /// <summary>The families to look for a model in, for a piece on <paramref name="family"/>'s ground: its own, the nearest ones, then the rest.</summary>
    public static IReadOnlyList<string> Order(string family) =>
        [family, .. Nearest.GetValueOrDefault(family, []), .. All.Where(f => f != family && !Nearest.GetValueOrDefault(family, []).Contains(f))];

    /// <summary>The model's name for a scenery row and a family (<c>scenery.rock.small</c>, <c>cold</c> → <c>scenery_rock_small_cold</c>).</summary>
    public static string ModelName(MapObjectDefinition definition, string family)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return $"{definition.Id.Replace('.', '_')}_{family}";
    }
}
