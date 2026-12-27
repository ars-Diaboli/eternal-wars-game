using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Editing;

/// <summary>
/// Where the editor lets things lie (ADR-250), asked by placing, moving and pasting and by the ghosts before a click: every cell on the map,
/// no overlaps except a neutral stack on a mine or deposit entrance, or a hero on its own town entrance. Entrances and heroes need passable terrain,
/// and the map's limits of some objects (ADR-070, ADR-140). A refusal is the first one met, in the order the cells are asked.
/// </summary>
public static class PlacementRules
{
    /// <summary>
    /// Whether an object's cell of kind <paramref name="cell"/> may lie on <paramref name="position"/>. <paramref name="moving"/> and
    /// <paramref name="movingHeroes"/> move along and do not stand in the way; <paramref name="painted"/> is terrain laid with the object (a
    /// paste), read before the map's.
    /// </summary>
    public static EditResult Fits(
        GameState scenario,
        MapPosition position,
        FootprintCell cell,
        IReadOnlySet<MapObject>? moving = null,
        IReadOnlySet<Hero>? movingHeroes = null,
        IReadOnlyDictionary<MapPosition, TerrainType>? painted = null,
        MapObjectKind? placing = null)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        if (!scenario.Map.Contains(position))
        {
            return EditResult.OutOfBounds;
        }

        if (!scenario.ObjectFits(position, placing ?? MapObjectKind.Scenery, cell, moving)
            || (scenario.HeroAt(position) is { } hero && !(movingHeroes?.Contains(hero) ?? false)))
        {
            return EditResult.Overlaps;
        }

        if (cell is not (FootprintCell.Visit or FootprintCell.Adjacent))
        {
            return EditResult.Ok;
        }

        var terrain = painted is not null && painted.TryGetValue(position, out var laid) ? laid : scenario.Map.GetTerrain(position);
        return scenario.Terrains.IsPassable(terrain) ? EditResult.Ok : EditResult.ImpassableTerrain;
    }

    /// <summary>Whether an object of <paramref name="definition"/> fits with its top-left tile on <paramref name="topLeft"/>: its cells' first refusal.</summary>
    public static EditResult Fits(GameState scenario, MapObjectDefinition definition, MapPosition topLeft)
    {
        ArgumentNullException.ThrowIfNull(definition);
        foreach (var (position, cell) in MapObject.Create(default, definition, topLeft).OccupiedCells())
        {
            if (Fits(scenario, position, cell, placing: definition.Kind) is var fits and not EditResult.Ok)
            {
                return fits;
            }
        }

        return EditResult.Ok;
    }

    /// <summary>
    /// Whether a hero of <paramref name="owner"/> may stand on <paramref name="position"/> (not counting the player's limit of heroes).
    /// <paramref name="moving"/> and <paramref name="movingHeroes"/> move along and do not stand in the way.
    /// </summary>
    public static EditResult FitsHero(
        GameState scenario,
        MapPosition position,
        PlayerId owner,
        IReadOnlySet<MapObject>? moving = null,
        IReadOnlySet<Hero>? movingHeroes = null)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        if (!scenario.Map.Contains(position))
        {
            return EditResult.OutOfBounds;
        }

        if ((scenario.HeroAt(position) is { } other && !(movingHeroes?.Contains(other) ?? false))
            || (scenario.ObjectCellAt(position) is { } cell && !(moving?.Contains(cell.Object) ?? false) && !MapValidator.IsOwnTownEntrance(cell, owner)))
        {
            return EditResult.Overlaps;
        }

        return scenario.Terrains.IsPassable(scenario.Map.GetTerrain(position)) ? EditResult.Ok : EditResult.ImpassableTerrain;
    }

    /// <summary>
    /// Whether the map may hold the objects of <paramref name="added"/> as well: at most <see cref="MagiWindow.MaxEyes"/> Eyes of the Magi of
    /// a colour, at most <see cref="GrailRules.MaxObelisks"/> obelisks.
    /// </summary>
    public static EditResult CheckLimits(GameState scenario, IEnumerable<MapObjectDefinition> added)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(added);
        var definitions = added as IReadOnlyCollection<MapObjectDefinition> ?? [.. added];
        var eyes = definitions.Where(d => d.Kind == MapObjectKind.MagiEye).GroupBy(d => d.Colour);
        if (eyes.Any(colour => colour.Count() + scenario.Objects.OfType<MagiEye>().Count(e => e.Colour == colour.Key) > MagiWindow.MaxEyes))
        {
            return EditResult.TooManyEyes;
        }

        return definitions.Count(d => d.Kind == MapObjectKind.Obelisk) is > 0 and var obelisks && obelisks + scenario.ObjectsOf<Obelisk>().Count() > GrailRules.MaxObelisks
            ? EditResult.TooManyObelisks
            : EditResult.Ok;
    }
}
