using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

public enum SiteMechanism { Hammer, Beacon, Scree, Thaw, Reclamation, Litter }

public static class EnvironmentalMotion
{
    // Two tiles beyond the observatory's 2×2 footprint.
    private const int ShoreMin = -2, ShoreMax = 3;

    public static bool RevealsShore(AdventureMap map, MapPosition at, IReadOnlyList<MapPosition> positions,
        Func<MapPosition, bool> explored)
    {
        for (var i = 0; i < positions.Count; i++)
        {
            var tile = positions[i];
            if (tile.Level == at.Level && tile.X - at.X is >= ShoreMin and <= ShoreMax &&
                tile.Y - at.Y is >= ShoreMin and <= ShoreMax && IsKnownWater(map, tile, explored))
                return true;
        }

        return false;
    }

    private static bool IsKnownWater(AdventureMap map, MapPosition tile, Func<MapPosition, bool> explored) =>
        map.Contains(tile) && explored(tile) && map.GetTerrain(tile) is TerrainType.Water or TerrainType.ShallowWater;

    // Abandoned mines are original sites until restored. Their age follows map days,
    // including across save/load. Never age a neutral but intact resource site.
    public static float Regrowth(GameDate date) => Math.Clamp((date.AbsoluteDay - 1) / 28f, 0, 1);

    public static SiteMechanism? Select(AdventureMap map, KnownObject known, Func<MapPosition, bool> explored)
    {
        var id = known.Definition.Id;
        var at = known.Position;
        if (id == BuiltInMapObjects.WarMachineFactory) return SiteMechanism.Hammer;
        if (id == BuiltInMapObjects.Observatory)
        {
            for (var y = ShoreMin; y <= ShoreMax; y++)
            for (var x = ShoreMin; x <= ShoreMax; x++)
            {
                if (IsKnownWater(map, at.Offset(x, y), explored))
                    return SiteMechanism.Beacon;
            }

            return null;
        }

        if (known.Definition.Becomes is not null && known.Definition.Resource is { } resource &&
            id == BuiltInMapObjects.AbandonedMineId(resource))
        {
            return map.GetTerrain(at) is TerrainType.Grass or TerrainType.Dirt or TerrainType.ForestFloor or TerrainType.Swamp or TerrainType.Highlands
                ? SiteMechanism.Reclamation : null;
        }

        if (id.StartsWith("scenery.ice-ridge.", StringComparison.Ordinal)) return SiteMechanism.Thaw;
        if (id.StartsWith("scenery.mountain.", StringComparison.Ordinal) && SceneryDressing.Sample(at, 97) < .42f)
            return SiteMechanism.Scree;
        if (id.StartsWith("scenery.ruins.", StringComparison.Ordinal) || id == "scenery.hamlet.fire-damaged-inn")
            return SiteMechanism.Litter;
        return null;
    }
}
