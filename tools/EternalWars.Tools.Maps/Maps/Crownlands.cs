using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Six duchies in three alliances around an empty throne: farmland and royal roads, and a walled capital in the middle.</summary>
internal static partial class Atlas
{
    public static Composer Crownlands()
    {
        var c = new Composer("The Crownlands",
            "The old king is dead, and he named no heir. Six dukes ride for the capital, two by two, each sure that the other one will step aside.", 128, 128, Grass) { FixedPlots = true };

        c.Patches(Dirt, 0.12, 9, [Grass]);
        c.Patches(ForestFloor, 0.17, 13, [Grass]);
        c.Patches(Highlands, 0.13, 13, [Grass]);
        c.Border(Rock, 2.2, 1.1);

        // Mountains between the duchies, woods and lakes between the mountains.
        c.Band(Rock, 6, [(64, 4), (63, 16), (66, 26)], 0.7);
        c.Band(Rock, 6, [(64, 124), (65, 112), (62, 102)], 0.7);
        c.Band(Rock, 6, [(4, 44), (16, 46), (26, 43)], 0.7);
        c.Band(Rock, 6, [(124, 44), (112, 46), (102, 43)], 0.7);
        c.Band(Rock, 6, [(4, 84), (16, 82), (26, 85)], 0.7);
        c.Band(Rock, 6, [(124, 84), (112, 82), (102, 85)], 0.7);
        c.Blob(Water, 42, 30, 7, 5, 0.6);
        c.Blob(Water, 86, 98, 7, 5, 0.6);
        c.Blob(Water, 94, 34, 5, 6, 0.6);
        c.Blob(Water, 34, 94, 5, 6, 0.6);

        // The capital's hill and its moat of lakes, open on four sides.
        c.Blob(Highlands, 64, 64, 15, 14, 0.3);
        c.Band(Water, 4, [(50, 57), (55, 48), (61, 46)], 0.5);
        c.Band(Water, 4, [(68, 46), (74, 48), (79, 57)], 0.5);
        c.Band(Water, 4, [(50, 72), (55, 81), (61, 83)], 0.5);
        c.Band(Water, 4, [(68, 83), (74, 81), (79, 72)], 0.5);
        c.Rim(Dirt, Water, 1.2, [Grass], 0.7);
        c.Tidy();

        ResourceType[] one = [ResourceType.Crystal];
        c.Start(0, "Ravensmere", 26, 13, Kits.Farmland, null, one, mood: AtmospherePreset.Morning);
        c.Start(1, "Hartsfield", 94, 13, Kits.Farmland, null, one, mood: AtmospherePreset.Morning);
        c.Start(2, "Eastmarch", 111, 60, Kits.Farmland, null, one, mood: AtmospherePreset.Morning);
        c.Start(3, "Thornwall", 94, 107, Kits.Farmland, null, one, mood: AtmospherePreset.Morning);
        c.Start(4, "Greywater", 26, 107, Kits.Farmland, null, one, mood: AtmospherePreset.Morning);
        c.Start(5, "Westgard", 9, 60, Kits.Farmland, null, one, mood: AtmospherePreset.Morning);
        c.Region("Kingsholm", 64, 66, Kits.OldKingdom, 4, [ResourceType.Gold, ResourceType.Gold, ResourceType.Gold], 0.5, 6, mood: AtmospherePreset.GoldenHour);
        c.Region("the King's Chase", 64, 34, Kits.Woodland, 3, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.62, mood: AtmospherePreset.SunlitCanopy);
        c.Region("the Queen's Wood", 64, 96, Kits.Woodland, 3, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.62, mood: AtmospherePreset.SunlitCanopy);
        c.Region("the West Weald", 32, 64, Kits.Woodland, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.62);
        c.Region("the East Weald", 96, 64, Kits.Woodland, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.62);
        c.Region("Ravenfell", 14, 34, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Crystal], 0.6);
        c.Region("Hartfell", 114, 34, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Crystal], 0.6);
        c.Region("Thornfell", 114, 95, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Sulfur, ResourceType.Crystal], 0.6);
        c.Region("Greyfell", 14, 95, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Sulfur, ResourceType.Crystal], 0.6);

        c.Town("haven", 61, 60, "Kingsholm", garrison: 14000, troops: ["haven.archer", "haven.monk", "haven.champion"], built: ["fort:2", "town-hall:2", "marketplace", "blacksmith", "mage-guild"]);
        c.Town(null, 28, 58, "Westweald", garrison: 4000);
        c.Town(null, 93, 58, "Eastweald", garrison: 4000);
        c.Town(null, 61, 28, "Huntsman's Rest", garrison: 6500);
        c.Town(null, 61, 91, "Queen's Rest", garrison: 6500);
        c.Put(BuiltInMapObjects.University, 55, 60);
        c.Put(BuiltInMapObjects.WarAcademy, 72, 61);
        c.Put(BuiltInMapObjects.MapTavern, 58, 71);
        c.Put(BuiltInMapObjects.Marketplace, 69, 71);
        c.Site("artifact.relic", 64, 56, 15000, ["haven.champion", "haven.radiant-spirit"]);

        c.River(RiverType.Clear, (47, 33), (52, 40), (56, 47));
        c.River(RiverType.Clear, (72, 82), (78, 90), (82, 96));
        c.River(RiverType.Clear, (90, 38), (82, 44), (76, 49));
        c.River(RiverType.Clear, (52, 78), (45, 84), (38, 91));
        c.River(RiverType.Clear, (36, 28), (22, 32), (4, 30));
        c.River(RiverType.Clear, (92, 100), (106, 97), (124, 99));

        c.Road(RoadType.Cobblestone, (29, 19), (44, 42), (56, 62), (64, 66));
        c.Road(RoadType.Cobblestone, (97, 19), (86, 44), (73, 62), (64, 66));
        c.Road(RoadType.Cobblestone, (97, 113), (84, 88), (73, 70), (64, 66));
        c.Road(RoadType.Cobblestone, (29, 113), (44, 88), (56, 70), (64, 66));
        c.Road(RoadType.Cobblestone, (12, 66), (31, 64), (47, 65), (64, 66));
        c.Road(RoadType.Cobblestone, (114, 66), (96, 64), (81, 65), (64, 66));
        c.Road(RoadType.Gravel, (29, 19), (48, 20), (64, 34), (80, 20), (97, 19));
        c.Road(RoadType.Gravel, (29, 113), (48, 109), (64, 97), (80, 109), (97, 113));
        c.Road(RoadType.Gravel, (29, 19), (16, 34), (30, 46), (31, 64), (30, 82), (16, 95), (29, 113));
        c.Road(RoadType.Gravel, (97, 19), (112, 34), (98, 46), (96, 64), (98, 82), (112, 95), (97, 113));
        c.Road(RoadType.Gravel, (64, 34), (64, 66), (64, 97));
        c.Road(RoadType.Dirt, (12, 66), (12, 54), (16, 34));
        c.Road(RoadType.Dirt, (12, 66), (12, 78), (16, 95));
        c.Road(RoadType.Dirt, (114, 66), (116, 54), (112, 34));
        c.Road(RoadType.Dirt, (114, 66), (116, 78), (112, 95));

        // Every duchy has a village, fields and an orchard by its town; the capital has its suburbs and its walls.
        foreach (var (x, y) in new[] { (29, 13), (97, 13), (114, 60), (97, 107), (29, 107), (12, 60) })
        {
            c.Scene(Scenes.Village, x + 10, y + 5, 6, 5, 8);
            c.Scene(Scenes.Farm, x - 11, y + 6, 6, 5, 7);
            c.Rows(Scenes.Orchard, x + 6, y - 4, 3, 2, 2, 2);
            c.Rows(Scenes.Fields, x - 10, y - 4, 2, 2, 3, 2);
            c.Scene(Scenes.Sheaves, x, y + 12, 6, 3, 4);
        }

        c.Scene(Scenes.Village, 64, 72, 9, 4, 9);
        c.Scene(Scenes.FallenCity, 64, 53, 9, 4, 8);
        c.Line(["wall.h4", "wall.h3"], 5, (52, 58), (60, 51));
        c.Line(["wall.h4", "wall.h3"], 5, (69, 51), (77, 58));
        c.Scene(Scenes.Woodcutters, 57, 38, 7, 5, 7);
        c.Scene(Scenes.Woodcutters, 71, 100, 7, 5, 7);
        c.Scene(Scenes.SylvanGrove, 36, 70, 7, 6, 6);
        c.Scene(Scenes.SylvanGrove, 91, 70, 7, 6, 6);
        c.Scene(Scenes.Battlefield, 48, 52, 6, 5, 6);
        c.Scene(Scenes.Battlefield, 81, 77, 6, 5, 6);

        c.Sign(48, 47, "The King's Road. Keep left, keep moving, keep the peace.");
        c.Sign(82, 83, "The King's Road. Under repair since the king.");
        c.Quest("the king's seal", 76, 33, QuestForms.Resources(Composer.Goods((ResourceType.Gold, 3000)),
                "I was the king's sealbearer, and I still have what I carried. Pay my passage out of this country, and you may tell people he left it to you.",
                Composer.Gives("candle-of-the-pious"), Composer.Teaches(3000)),
            "Three thousand, and I was never here.", "Then the king is dead, and long live you.");
        c.Quest("the master mason", 47, 97, QuestForms.Resources(Composer.Goods((ResourceType.Ore, 15), (ResourceType.Lumber, 10)),
                "I built the walls of Kingsholm, and I am building better ones. Give me stone and timber, and the men I no longer need are yours.",
                Composer.Sends("haven.archer", 16), Composer.Gives(ResourceType.Gold, 2000)),
            "Fifteen of stone, ten of timber. I do not work with less.", "Good stone. Take the men. They were eating too much.");

        c.Cropland(
            (35, 9, "bloom"), (39, 9, "pear"), (37, 11, "bloom"), (19, 9, "shoots"),
            (22, 9, "rye"), (103, 11, "bloom"), (105, 11, "pear"), (120, 56, "pear"),
            (124, 56, "bloom"), (124, 58, "pear"), (107, 56, "shoots"), (107, 58, "rye"),
            (105, 103, "pear"), (107, 105, "bloom"), (87, 103, "shoots"), (90, 105, "rye"),
            (35, 103, "bloom"), (37, 103, "pear"), (19, 105, "rye"), (18, 56, "bloom"),
            (20, 58, "pear"), (5, 56, "rye"), (5, 58, "shoots"));

        c.Players(6, teams: [0, 1, 2, 0, 1, 2]);
        c.Story(
            "The king died in the spring, at table, before he could finish the sentence. The word he was about to say was a name.",
            "His guard still holds Kingsholm and lets nobody in. Six duchies have mustered. Each duke has sworn himself to the one on the far side of the realm, for now.");
        c.Outpost(BuiltInMapObjects.Garrison, 81, 53, ("haven.pikeman", 22), ("haven.archer", 12));

        c.ShrineSchools(1, TownIds.Haven, TownIds.Academy, TownIds.Haven, TownIds.Sylvan, TownIds.Sylvan, TownIds.Sylvan);
        c.ShrineSchools(2, TownIds.Haven, TownIds.Haven, TownIds.Sylvan, TownIds.Haven, TownIds.Academy);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(3), 43, 54);

        c.Rumours(
            "The eastern watch still guards the road to Kingsholm. Nobody has told them the king is dead.",
            "The guard of Kingsholm has pay for one more season. After that, the gate is a question of price.",
            "There is a treasury under the palace, and a door to it that only opens inwards.",
            "The dukes all swore on the same holy book. The bishop noticed that it was about cookery.");
        return c;
    }
}
