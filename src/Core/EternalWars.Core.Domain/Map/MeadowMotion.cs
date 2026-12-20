using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

public enum FlightKind { Leaf, Butterfly, Midge }

/// <summary>One possible flight on an existing open patch. Stable across changes of camera, chunk or viewer.</summary>
public static class MeadowMotion
{
    public static FlightKind? Flight(MapPosition tile, TerrainType terrain, Habitat habitat, ClutterKind piece)
    {
        var chance = GroundClutter.Unit(GroundClutter.Seed(tile), 51);
        return terrain switch
        {
            TerrainType.ForestFloor when chance < 0.095f => FlightKind.Leaf,
            TerrainType.Grass or TerrainType.Highlands when piece == ClutterKind.Flower
                && habitat == Habitat.Flowers && chance < 0.18f => FlightKind.Butterfly,
            TerrainType.Swamp or TerrainType.ShallowWater when chance < 0.13f => FlightKind.Midge,
            _ => null,
        };
    }

    public static bool Floats(string model) => model is "clutter_frogbit" or "clutter_duckweed" or "clutter_white_water_lily"
        or "clutter_water_crowfoot" or "clutter_lotus_bud" or "clutter_fringed_hearts";
}
