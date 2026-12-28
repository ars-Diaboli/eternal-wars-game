using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Four islands and the reefs between them: sandbars to wade, portals to risk, wrecks everywhere.</summary>
internal static partial class Atlas
{
    public static Composer ShatteredCoast()
    {
        var c = new Composer("Shattered Coast",
            "Four islands, joined by sandbars at low tide and by old portals at any tide. What the sea breaks, it leaves on the reefs.", 96, 96, Water) { FixedPlots = true };

        // The home islands, each with its hills; the middle island; four reefs between.
        foreach (var (x, y) in new[] { (19, 19), (77, 19), (77, 77), (19, 77) })
        {
            c.Blob(Grass, x, y, 17, 16, 0.4);
        }

        c.Blob(ForestFloor, 11, 25, 7, 7, 0.6, [Grass]);
        c.Blob(Highlands, 84, 13, 8, 7, 0.6, [Grass]);
        c.Blob(ForestFloor, 85, 71, 7, 7, 0.6, [Grass]);
        c.Blob(Highlands, 12, 84, 8, 7, 0.6, [Grass]);
        c.Blob(Grass, 48, 48, 14, 13, 0.5);
        c.Blob(Rock, 48, 45, 4, 3, 0.7);
        c.Blob(Sand, 48, 15, 10, 9, 0.7);
        c.Blob(Sand, 48, 81, 10, 9, 0.7);
        c.Blob(Sand, 15, 48, 9, 9, 0.7);
        c.Blob(Sand, 81, 48, 9, 9, 0.7);
        c.Patches(Dirt, 0.1, 6, [Grass]);
        c.Rim(Beach, Water, 2.6, [Grass, ForestFloor, Highlands, Sand], 0.8);

        // Sandbars under a foot of water.
        c.Band(ShallowWater, 5, [(30, 19), (66, 18)], 0.5, [Water]);
        c.Band(ShallowWater, 5, [(30, 77), (66, 78)], 0.5, [Water]);
        c.Band(ShallowWater, 5, [(19, 30), (18, 66)], 0.5, [Water]);
        c.Band(ShallowWater, 5, [(77, 30), (78, 66)], 0.5, [Water]);
        c.Band(ShallowWater, 5, [(48, 20), (48, 76)], 0.5, [Water]);
        c.Rim(ShallowWater, Beach, 1.6, [Water], 0.9);
        c.Tidy();

        c.Start(0, "Gullhaven", 14, 12, Kits.Coast, null, [ResourceType.Mercury], mood: AtmospherePreset.ClearCoast);
        c.Start(1, "Stormcliff", 74, 13, Kits.Coast, null, [ResourceType.Mercury], mood: AtmospherePreset.ClearCoast);
        c.Start(2, "Anchor Bay", 74, 72, Kits.Coast, null, [ResourceType.Mercury], mood: AtmospherePreset.ClearCoast);
        c.Start(3, "Saltspire", 15, 73, Kits.Coast, null, [ResourceType.Mercury], mood: AtmospherePreset.ClearCoast);
        c.Region("Lighthouse Isle", 48, 50, Kits.OldKingdom, 4, [ResourceType.Gold, ResourceType.Gold], 0.5, 6, mood: AtmospherePreset.StormySea);
        c.Region("the North Reef", 48, 15, Kits.Coast, 2, [ResourceType.Gold, ResourceType.Crystal, ResourceType.Sulfur], 0.5, 6, mood: AtmospherePreset.SeaMist);
        c.Region("the South Reef", 48, 81, Kits.Coast, 2, [ResourceType.Gold, ResourceType.Crystal, ResourceType.Sulfur], 0.5, 6, mood: AtmospherePreset.SeaMist);
        c.Region("the West Reef", 15, 48, Kits.Coast, 2, [ResourceType.Gold, ResourceType.Crystal, ResourceType.Sulfur], 0.5, 6, mood: AtmospherePreset.SeaMist);
        c.Region("the East Reef", 81, 48, Kits.Coast, 2, [ResourceType.Gold, ResourceType.Crystal, ResourceType.Sulfur], 0.5, 6, mood: AtmospherePreset.SeaMist);

        c.Town(null, 45, 50, "Lastlight", garrison: 8500);
        c.Put(BuiltInMapObjects.Observatory, 47, 39);
        c.Put(BuiltInMapObjects.SurfaceCartographer, 55, 48);
        c.Site("artifact.relic", 39, 48, 13000, ["academy.naga-queen", "swamp-bestiary.wyvern-monarch"]);

        // From each home island a portal to the reef across the map.
        c.Link(BuiltInMapObjects.TwoWayMonolith, (28, 27, 0), (56, 81, 0));
        c.Link(BuiltInMapObjects.TwoWayMonolith, (68, 27, 0), (12, 54, 0));
        c.Link(BuiltInMapObjects.TwoWayMonolith, (68, 68, 0), (40, 13, 0));
        c.Link(BuiltInMapObjects.TwoWayMonolith, (28, 68, 0), (85, 42, 0));

        c.Road(RoadType.Gravel, ShallowWater, (17, 18), (33, 19), (48, 15), (64, 18), (77, 19));
        c.Road(RoadType.Gravel, ShallowWater, (18, 79), (33, 77), (48, 81), (64, 78), (77, 78));
        c.Road(RoadType.Gravel, ShallowWater, (17, 18), (19, 33), (15, 48), (18, 64), (18, 79));
        c.Road(RoadType.Gravel, ShallowWater, (77, 19), (77, 33), (81, 48), (78, 64), (77, 78));
        c.Road(RoadType.Dirt, ShallowWater, (48, 15), (48, 34), (48, 56), (48, 81));

        c.Scene(Scenes.BeachVillage, 25, 12, 6, 5, 7);
        c.Scene(Scenes.BeachVillage, 68, 13, 6, 5, 7);
        c.Scene(Scenes.BeachVillage, 68, 82, 6, 5, 7);
        c.Scene(Scenes.BeachVillage, 26, 83, 6, 5, 7);
        c.Scene(Scenes.Wrecks, 48, 12, 9, 7, 9);
        c.Scene(Scenes.Wrecks, 48, 84, 9, 7, 9);
        c.Scene(Scenes.Wrecks, 14, 47, 8, 8, 9);
        c.Scene(Scenes.Wrecks, 82, 49, 8, 8, 9);
        c.Scene(Scenes.FallenCity, 48, 45, 11, 7, 10);
        c.Scene(Scenes.DrownedCity, 48, 60, 9, 5, 7);
        c.Landmark("skeleton.leviathan", 53, 84, 9);
        c.Landmark("skeleton.whale-ribs", 11, 43, 9);

        // The stern washed up below the stacks, among the pools on the falling tide.
        c.Redress(
            (71, 61, "outcrop.authored-regional-shore-stacks"),
            (70, 62, "relic.authored-regional-shore-stern"),
            (73, 62, "outcrop.authored-regional-shore-pools"),
            (67, 65, "relic.authored-regional-shore-capstan"));

        c.Sign(28, 21, "Low tide twice a day. High tide twice a day. Know which one you are standing in.");
        c.Sign(50, 34, "Lighthouse Isle. The lamp is lit. The keeper is not to be disturbed.");
        c.Quest("the keeper's lamp", 42, 56, QuestForms.Resources(Composer.Goods((ResourceType.Lumber, 8), (ResourceType.Sulfur, 5)),
                "The lamp must burn till morning, and I have nothing left to burn. Timber and sulfur, please. There are ships out there. There are always ships.",
                Composer.Gives(ResourceType.Gold, 3000), Composer.Gives("spyglass")),
            "Timber for the fire, sulfur for the colour. They look for the colour.", "Now they will see it. Now they will all come home.");

        c.Cropland(
            (86, 31, "lodged"), (71, 71, "fallow"), (29, 87, "swath"), (12, 14, "pear"));

        c.Players(4);
        c.Story(
            "There was one coast here once. In a single night the sea took it apart and left four pieces, and a lighthouse to mourn them.",
            "The islanders wade the sandbars to trade, to steal, and lately to fight. Whoever keeps the light decides which ships come in.");
        c.OneWay((41, 45), (47, 15));
        c.OneWay((52, 51), (46, 80));

        c.ShrineSchools(1, TownIds.Sylvan, TownIds.Sylvan, TownIds.Sylvan, TownIds.Sylvan);
        c.ShrineSchools(2, TownIds.Academy, TownIds.Academy, TownIds.Academy, TownIds.Academy, TownIds.Haven);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 40, 48);

        c.Rumours(
            "The island portals cast you out to the north and south reefs. Neither will bring you back.",
            "The portals were built so the priests would not have to get their feet wet.",
            "A leviathan lies on the South Reef. The gulls will not land on it.",
            "The lighthouse keeper has not been seen to eat, sleep or age.");
        return c;
    }
}
