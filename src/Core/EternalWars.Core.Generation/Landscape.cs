using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Generation;

/// <summary>Local surroundings of generated features. Influence changes the choice and order of legal
/// placements only. No extra blockers, reserves or changes to the zone's density budget (ADR-637).</summary>
internal sealed class Landscape(GeneratedMap map)
{
    [Flags]
    internal enum Feature : ushort
    {
        None = 0, Road = 1, Bank = 2, Town = 4, Timber = 8, Rock = 16, Landmark = 32, Pool = 64, Outlet = 128, Mill = 256,
    }

    private readonly Feature[] _near = new Feature[map.TileCount];

    public Feature At(MapPosition tile) => map.TileIndex(tile) is var i and >= 0 ? _near[i] : Feature.None;

    public void Mark(MapPosition centre, int radius, Feature feature)
    {
        for (var y = -radius; y <= radius; y++)
        {
            for (var x = -radius; x <= radius; x++)
            {
                if (map.TileIndex(centre.Offset(x, y)) is var i and >= 0) _near[i] |= feature;
            }
        }
    }

    public void Record(MapObject item)
    {
        if (item is Town)
        {
            foreach (var (cell, _) in item.OccupiedCells()) Mark(cell, 4, Feature.Town);
        }
        else if (item is Mine mine)
        {
            var body = mine.Position.Offset(1, 0);
            Mark(body, 3, mine.Resource switch
            {
                ResourceType.Lumber => Feature.Timber,
                ResourceType.Mercury => Feature.Pool,
                _ => Feature.Rock,
            });
        }
        else if (item.Definition.Id == BuiltInMapObjects.WaterWheel)
        {
            // A dry zone can still supply a millpond from its normal scenery and water budget.
            if (!Beside(item.Definition, item.Position, Feature.Bank)) Mark(item.Position, 2, Feature.Mill);
        }
        else if (item is Scenery)
        {
            var kind = SceneryPlacer.KindOf(item.Definition);
            if (kind is "lake" or "pond")
            {
                foreach (var (cell, _) in item.OccupiedCells()) Mark(cell, 2, Feature.Pool);
            }
            else if (kind is "skeleton" or "butte" or "volcano" or "relic")
            {
                foreach (var (cell, _) in item.OccupiedCells()) Mark(cell, 2, Feature.Landmark);
            }
        }
        else if (item.Definition.Footprint is { HasVisit: true, Width: > 1 })
        {
            Mark(item.VisitPosition, 2, Feature.Landmark);
        }
    }

    public static Feature Preference(string id) => id switch
    {
        BuiltInMapObjects.WaterWheel => Feature.Bank,
        BuiltInMapObjects.Ruins or BuiltInMapObjects.MapTavern or BuiltInMapObjects.Marketplace => Feature.Road | Feature.Town,
        _ => Feature.None,
    };

    public bool Beside(MapObjectDefinition site, MapPosition topLeft, Feature wanted)
    {
        foreach (var cell in site.Footprint.OccupiedCells)
        {
            if ((At(topLeft.Offset(cell.Dx, cell.Dy)) & wanted) != 0) return true;
        }

        return false;
    }

    /// <summary>Three stable passes over the shuffled anchors. Ridges, woodlands and oases get first claim,
    /// open ground around inhabitants and landmark silhouettes last claim.</summary>
    public int Priority(MapPosition p, bool large)
    {
        var near = At(p);
        if ((near & (Feature.Town | Feature.Landmark)) != 0) return 2;
        if ((near & (Feature.Timber | Feature.Rock | Feature.Outlet | Feature.Mill)) != 0) return 0;
        if (!large && (near & (Feature.Bank | Feature.Pool)) != 0) return 0;
        var land = map.Geography.At(p);
        return land.Rise >= 35 || land.Woods >= 28 ? 0 : 1;
    }

    public int Weight(MapPosition tile, string kind)
    {
        var land = map.Geography.At(tile);
        var near = At(tile);
        var settled = (near & Feature.Town) != 0;
        var water = (near & (Feature.Bank | Feature.Pool)) != 0;
        if (kind is "lake" or "pond")
        {
            if (kind == "pond" && (near & (Feature.Mill | Feature.Pool)) == Feature.Mill) return 56;
            if ((near & Feature.Outlet) != 0) return 24;
            return land.Rise < -15 && land.Moisture > 0 ? 7 : 1;
        }

        if (kind is "ruins" or "wall" or "relic" or "hamlet" or "farmyard")
        {
            return settled || (near & Feature.Road) != 0 ? 22 : 1;
        }

        if (kind == "scrub" && water) return 20;
        return SceneryPlacer.GroupOf(kind) switch
        {
            "woods" when (near & Feature.Timber) != 0 => 26,
            "stone" when (near & Feature.Rock) != 0 => 24,
            "woods" when settled => 1,
            "woods" when water => 12,
            "woods" => land.Woods >= 18 ? 11 : land.Rise >= 24 ? 1 : 3,
            "stone" => land.Rise >= 24 ? 13 : land.Rise < -12 ? 1 : 3,
            "wet" => water || land.Moisture > 23 ? 9 : 1,
            _ => 3,
        };
    }
}
