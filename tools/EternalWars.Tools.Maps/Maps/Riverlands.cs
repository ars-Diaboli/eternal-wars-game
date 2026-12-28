using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>One great river from the hills to the sea, two alliances on its banks: four fords, an island between its arms and a green delta.</summary>
internal static partial class Atlas
{
    public static Composer Riverlands()
    {
        var c = new Composer("Riverlands",
            "The Great Slow comes down from the hills, parts around Ferryman's Isle and loses itself in the delta. Two allies hold the west bank and two the east, and there are only so many fords.",
            112, 112, Grass) { FixedPlots = true };

        c.Patches(ForestFloor, 0.2, 13, [Grass]);
        c.Patches(Dirt, 0.1, 9, [Grass]);
        c.Blob(Highlands, 56, 2, 60, 15, 0.45);
        c.Border(Rock, 2.2, 1.1);
        c.Blob(Rock, 34, 6, 8, 5, 0.7);
        c.Blob(Rock, 78, 6, 8, 5, 0.7);

        // Hills behind the middle of each bank part the upstream ally from the one downstream.
        c.Band(Rock, 5, [(4, 50), (12, 52), (19, 49)], 0.7);
        c.Band(Rock, 5, [(108, 50), (100, 52), (93, 49)], 0.7);

        // The sea and the delta.
        c.Blob(Water, 56, 116, 64, 11, 0.3);
        c.Blob(Swamp, 56, 97, 26, 12, 0.5);
        c.Rim(Beach, Water, 2.4, [Grass, ForestFloor, Dirt], 0.8);

        // The Great Slow: one bed, two arms round the isle, three mouths.
        c.Band(Water, 5, [(57, 3), (52, 14), (59, 26), (55, 38)], 0.4);
        c.Band(Water, 4.6, [(55, 38), (43, 47), (42, 60), (55, 72)], 0.4);
        c.Band(Water, 4.6, [(55, 38), (69, 46), (70, 61), (55, 72)], 0.4);
        c.Band(Water, 5, [(55, 72), (58, 82), (54, 88)], 0.4);
        c.Band(Water, 4, [(54, 88), (41, 96), (35, 110)], 0.4);
        c.Band(Water, 4, [(54, 88), (57, 100), (55, 110)], 0.4);
        c.Band(Water, 4, [(54, 88), (70, 96), (77, 110)], 0.4);
        c.Rim(Dirt, Water, 0.9, [Grass, ForestFloor], 1.2);

        // Fords.
        foreach (var (x, y, dx) in new[] { (57, 23, 7), (43, 54, 6), (69, 54, 6), (57, 79, 7), (40, 98, 5), (56, 99, 5), (71, 98, 5) })
        {
            c.Band(ShallowWater, 4.4, [(x - dx, y), (x + dx, y)], 0.2, [Water]);
        }

        c.Tidy();

        c.Start(0, "Otterholt", 14, 21, Kits.Farmland, null, [ResourceType.Crystal], mood: AtmospherePreset.Morning);
        c.Start(1, "Reedmere", 14, 72, Kits.Farmland, null, [ResourceType.Crystal], mood: AtmospherePreset.Morning);
        c.Start(2, "Heronsgate", 92, 21, Kits.Farmland, null, [ResourceType.Crystal], mood: AtmospherePreset.Morning);
        c.Start(3, "Willowbank", 92, 72, Kits.Farmland, null, [ResourceType.Crystal], mood: AtmospherePreset.Morning);
        c.Region("Ferryman's Isle", 56, 55, Kits.OldKingdom, 4, [ResourceType.Gold, ResourceType.Gold], 0.5, 6, mood: AtmospherePreset.GoldenHour);
        ResourceType[] far = [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur];
        c.Region("the West Headwaters", 38, 21, Kits.Highland, 2, far, 0.6);
        c.Region("the East Headwaters", 74, 21, Kits.Highland, 2, far, 0.6);
        c.Region("the West Weald", 28, 54, Kits.Woodland, 2, far, 0.62, mood: AtmospherePreset.SunlitCanopy);
        c.Region("the East Weald", 84, 54, Kits.Woodland, 2, far, 0.62, mood: AtmospherePreset.SunlitCanopy);
        c.Region("the West Delta", 36, 90, Kits.Marsh, 2, far, 0.58, mood: AtmospherePreset.MistyMarsh);
        c.Region("the East Delta", 76, 90, Kits.Marsh, 2, far, 0.58, mood: AtmospherePreset.MistyMarsh);
        c.Region("the Mouths", 56, 98, Kits.Coast, 3, [ResourceType.Gold], 0.52, 6, size: 0.8, mood: AtmospherePreset.ClearCoast);

        c.Town("haven", 53, 50, "Ferrymoot", garrison: 10000, built: ["fort", "marketplace"]);
        c.Town(null, 25, 52, "Hollin", garrison: 4500);
        c.Town(null, 82, 52, "Alderley", garrison: 4500);
        c.Town("swamp-bestiary", 46, 95, "Eelmarket", garrison: 5500);
        c.Put(BuiltInMapObjects.Marketplace, 60, 52);
        c.Put(BuiltInMapObjects.MapTavern, 50, 58);
        c.Site("artifact.relic", 57, 60, 14000);

        // Brooks on both banks, crossed by the bank roads.
        c.River(RiverType.Clear, (4, 38), (20, 40), (34, 34), (52, 36));
        c.River(RiverType.Clear, (108, 38), (92, 40), (78, 34), (59, 36));
        c.River(RiverType.Clear, (4, 66), (22, 63), (34, 69), (51, 74));
        c.River(RiverType.Clear, (108, 66), (90, 63), (78, 69), (60, 74));
        c.River(RiverType.Muddy, (4, 92), (18, 94), (28, 104), (30, 108));
        c.River(RiverType.Muddy, (108, 92), (94, 94), (84, 104), (82, 108));

        c.Road(RoadType.Cobblestone, (17, 27), (24, 40), (28, 55), (24, 66), (17, 78));
        c.Road(RoadType.Cobblestone, (95, 27), (88, 40), (84, 55), (88, 66), (95, 78));
        c.Road(RoadType.Gravel, (17, 27), (38, 22), (57, 23), (74, 22), (95, 27));
        c.Road(RoadType.Gravel, (28, 55), (43, 54), (56, 56), (69, 54), (84, 55));
        c.Road(RoadType.Gravel, (17, 78), (38, 80), (57, 79), (74, 80), (95, 78));
        c.Road(RoadType.Dirt, (17, 78), (24, 92), (40, 98), (56, 99), (71, 98), (88, 92), (95, 78));

        foreach (var (x, y, side) in new[] { (17, 27, 1), (17, 78, 1), (95, 27, -1), (95, 78, -1) })
        {
            c.Scene(Scenes.Village, x + (9 * side), y + 6, 6, 5, 8);
            c.Scene(Scenes.Farm, x - (6 * side), y + 7, 6, 5, 7);
            c.Rows(Scenes.Orchard, x + (7 * side) - 2, y - 7, 3, 2, 2, 2);
            c.Rows(Scenes.Fields, x - (8 * side) - 2, y - 6, 2, 2, 3, 2);
        }

        c.Scene(Scenes.FishingVillage, 34, 25, 6, 5, 7);
        c.Scene(Scenes.FishingVillage, 78, 27, 6, 5, 7);
        c.Scene(Scenes.FishingVillage, 34, 95, 6, 5, 8);
        c.Redress((72, 98, "backwater.snag-jam"));
        c.Scene(Scenes.FishingVillage, 77, 95, 6, 5, 8);
        c.Scene(Scenes.BeachVillage, 57, 104, 9, 3, 6);
        c.Scene(Scenes.DrownedCity, 56, 65, 8, 4, 6);
        c.Scene(Scenes.FallenCity, 56, 47, 8, 4, 6);
        c.Scene(Scenes.Woodcutters, 24, 58, 6, 5, 7);
        c.Scene(Scenes.Woodcutters, 88, 58, 6, 5, 7);
        c.Scene(Scenes.SylvanGrove, 35, 60, 5, 5, 6);
        c.Scene(Scenes.SylvanGrove, 77, 60, 5, 5, 6);

        c.Sign(47, 24, "Upper Ford. Safe to the knee from May to October. Safe to the neck from October to May.");
        c.Sign(66, 80, "Lower Ford. Two crowns a head, one crown without.");
        c.Quest("the ferryman's oar", 62, 47, QuestForms.Resources(Composer.Goods((ResourceType.Lumber, 12)),
                "I have rowed the living across for sixty years, and the others for longer. My oar is worn through. Bring me good timber.",
                Composer.Gives("boots-of-the-wheel-runner"), Composer.Gives(ResourceType.Gold, 2000)),
            "Twelve of timber. Ash, if you can. Never willow. It remembers.", "A good oar. When your time comes, you ride for nothing.");

        c.Cropland(
            (24, 20, "bloom"), (24, 22, "pear"), (7, 21, "shoots"), (10, 21, "rye"),
            (10, 23, "shoots"), (22, 73, "bloom"), (7, 72, "rye"), (10, 72, "shoots"),
            (7, 74, "shoots"), (90, 20, "pear"), (86, 22, "bloom"), (90, 22, "bloom"),
            (104, 23, "rye"), (88, 71, "pear"), (90, 73, "bloom"), (104, 74, "shoots"));

        c.Players(4, teams: [0, 0, 1, 1]);
        c.Story(
            "The Great Slow has never cared who owned its banks. It gives fish to the west and floods to the east, and the next year it changes its mind.",
            "Ferrymoot has always belonged to both sides on alternate days. Last market day nobody could agree which day it was.");
        c.Outpost(BuiltInMapObjects.VerticalGarrison, 61, 58, ("haven.footman", 24), ("haven.archer", 10));
        c.Lookout(ObjectColour.Green, (60, 54), (55, 28), (63, 82));

        c.ShrineSchools(1, TownIds.Haven, TownIds.Haven, TownIds.Haven, TownIds.Haven, TownIds.Academy, TownIds.Sylvan);
        c.ShrineSchools(2, TownIds.Academy, TownIds.Sylvan, TownIds.Sylvan, TownIds.Sylvan);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(2), 55, 59);

        c.Rumours(
            "The green windows upriver and downriver both look over the east road on Ferryman's Isle.",
            "The river is lowest in the evening. So are the people who wait by the fords.",
            "The eels of the delta grow as long as a barge. The people of Eelmarket will tell you that it is the barge that grows.",
            "The ferryman was an old man when my grandmother was a girl.");
        return c;
    }
}
