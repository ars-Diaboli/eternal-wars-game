using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

public enum LocalWeather { None, Dust, Sunbeam, Mist, Heat, Canopy }

public static class WeatherSites
{
    // One stable candidate per three-by-three block. No game randomness or hidden neighbours.
    public static LocalWeather At(AdventureMap map, MapPosition p, Func<MapPosition, bool> known)
    {
        if (!known(p) || map.GetRoad(p) != RoadType.None ||
            map.GetAtmosphere(p) is { Particles: false } or { Intensity: 0 })
        {
            return LocalWeather.None;
        }

        var terrain = map.GetTerrain(p);
        if (terrain == TerrainType.Lava || map.GetRiver(p) == RiverType.Lava)
        {
            return LocalWeather.Heat;
        }

        if (map.GetRiver(p) == RiverType.Icy)
        {
            return LocalWeather.Mist;
        }

        if (p.Level != 0)
        {
            return LocalWeather.None;
        }

        if (terrain is TerrainType.Water or TerrainType.ShallowWater)
        {
            bool Cold(MapPosition other) => map.Contains(other) && known(other) &&
                map.GetTerrain(other) is TerrainType.Snow or TerrainType.Ice;

            return Cold(p with { X = p.X - 1 }) || Cold(p with { X = p.X + 1 }) ||
                Cold(p with { Y = p.Y - 1 }) || Cold(p with { Y = p.Y + 1 }) ? LocalWeather.Mist : LocalWeather.None;
        }

        return terrain switch
        {
            TerrainType.Sand or TerrainType.Wasteland => LocalWeather.Dust,
            TerrainType.ForestFloor => LocalWeather.Sunbeam,
            TerrainType.Grass or TerrainType.Dirt => LocalWeather.Canopy,
            _ => LocalWeather.None,
        };
    }
}
