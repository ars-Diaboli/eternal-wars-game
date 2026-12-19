using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

public enum TrailSurface { None, Snow, Dust, Vegetation }

/// <summary>Adventure reactions (ADR-645). Decide who witnessed an event before queuing any animation.</summary>
public static class MapReactions
{
    // A standard starting town has a hall, a fort and a tavern. Only permanent construction counts.
    public static byte Courtyard(Town town) =>
        (town.Buildings.Values.Sum(level => (long)level) + town.Dwellings.Values.Sum(level => (long)level)) switch
        {
            >= 13 => 3,
            >= 8 => 2,
            >= 4 => 1,
            _ => 0,
        };

    public static bool IsResourceSite(MapObjectDefinition definition) =>
        MapObjectKinds.Get(definition.Kind).Entrance == MapObjectKinds.EntranceRole.ResourceSite;

    // An intact neutral mine keeps its building. Deposits and ruins have their own natural effects.
    public static bool IdleMine(KnownObject known) =>
        known.Owner is null && known.Definition.Becomes is null && IsResourceSite(known.Definition);

    public static bool MineChanged(KnownObject before, KnownObject after) =>
        before.Id == after.Id && before.Position == after.Position && IsResourceSite(after.Definition)
        && after.Definition.Becomes is null && before.LastSeenDay is null && after.LastSeenDay is null
        && (before.Definition.Becomes == after.Definition.Id || before.Owner != after.Owner);

    public static bool WitnessedBattle(GameState state, PlayerId viewer, BattleSite site) =>
        (viewer == site.Attacker || viewer == site.Defender) && state.Fog.IsInSight(viewer, site.Position);

    public static bool WitnessedStep(GameState state, PlayerId viewer, Hero hero, MapPosition from, MapPosition to)
    {
        if (from.Level != to.Level || !state.Fog.IsInSight(viewer, from) || !state.Fog.IsInSight(viewer, to)
            || AdventureMagic.VeilConcealsAt(state, hero, viewer, from) || AdventureMagic.VeilConcealsAt(state, hero, viewer, to))
        {
            return false;
        }

        // A step into a defended entrance may immediately open a battle. Never signal that
        // approach to a third party, even on a client that only has a placeholder for the site.
        if (viewer == hero.Owner || state.Memory.At(viewer, to) is not { } site)
        {
            return true;
        }

        return site.Owner == viewer && !site.Look.MineGuarded;
    }

    public static TrailSurface Surface(AdventureMap map, MapPosition at)
    {
        var terrain = map.GetTerrain(at);
        if (map.GetRiver(at) != RiverType.None || terrain is TerrainType.Water or TerrainType.ShallowWater or TerrainType.Ice)
        {
            return TrailSurface.None;
        }

        return map.GetRoad(at) switch
        {
            RoadType.Cobblestone => TrailSurface.None,
            RoadType.Dirt or RoadType.Gravel => TrailSurface.Dust,
            _ when terrain == TerrainType.Snow => TrailSurface.Snow,
            _ when terrain is TerrainType.Grass or TerrainType.ForestFloor or TerrainType.Highlands
                or TerrainType.Tundra or TerrainType.Swamp => TrailSurface.Vegetation,
            _ when terrain is TerrainType.Dirt or TerrainType.Sand or TerrainType.Beach or TerrainType.Wasteland
                or TerrainType.Rough or TerrainType.CursedLands or TerrainType.CoalMine or TerrainType.RockyGround => TrailSurface.Dust,
            _ => TrailSurface.None,
        };
    }
}
