using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>A lake district over a flooded realm: green banks, roofs and arches in the shallows, and an old city on an island in the great mere.</summary>
internal static partial class Atlas
{
    public static Composer DrownedKingdom()
    {
        var c = new Composer("The Drowned Kingdom",
            "When the dams broke, a whole realm went under in a night. Its roads still run from lake to lake, a hand's breadth above the water.", 96, 72, Grass) { FixedPlots = true };

        c.Patches(ForestFloor, 0.24, 11, [Grass]);
        c.Patches(Highlands, 0.09, 10, [Grass]);

        // The great mere with the old city on it, and the smaller lakes around.
        c.Blob(Water, 48, 32, 24, 14, 0.45);
        c.Blob(Grass, 48, 32, 11.5, 7.5, 0.35);
        c.Blob(Water, 47, 7, 8, 4, 0.6);
        c.Blob(Water, 7, 37, 5, 6, 0.6);
        c.Blob(Water, 89, 37, 5, 6, 0.6);
        c.Blob(Water, 24, 55, 6, 5, 0.6);
        c.Blob(Water, 72, 55, 6, 5, 0.6);
        c.Blob(Water, 28, 13, 4, 3, 0.6);
        c.Blob(Water, 68, 13, 4, 3, 0.6);
        c.Blob(Water, 11, 65, 6, 4, 0.6);
        c.Blob(Water, 85, 65, 6, 4, 0.6);
        c.Rim(ShallowWater, Grass, 2.4, [Water], 0.9);
        c.Rim(Dirt, ShallowWater, 0.9, [Grass, ForestFloor], 1.2);
        c.Tidy();

        c.Start(0, "Weirwatch", 12, 13, Kits.Farmland, null, [ResourceType.Sulfur], mood: AtmospherePreset.Dawn);
        c.Start(1, "Lockgate", 78, 13, Kits.Farmland, null, [ResourceType.Sulfur], mood: AtmospherePreset.Dawn);
        c.Start(2, "Millrace", 45, 53, Kits.Farmland, null, [ResourceType.Sulfur], mood: AtmospherePreset.Dawn);
        c.Region("Old Caer", 48, 32, Kits.OldKingdom, 4, [ResourceType.Gold, ResourceType.Gold], 0.48, 6.5, mood: AtmospherePreset.SpectralMist);
        ResourceType[] far = [ResourceType.Gold, ResourceType.Mercury, ResourceType.Crystal];
        c.Region("the Upper Weirs", 48, 13, Kits.OldKingdom, 2, far, 0.58, mood: AtmospherePreset.SeaMist);
        c.Region("the Sunken Granges", 14, 48, Kits.OldKingdom, 2, far, 0.58, mood: AtmospherePreset.SeaMist);
        c.Region("the Bell Meadows", 82, 48, Kits.OldKingdom, 2, far, 0.58, mood: AtmospherePreset.SeaMist);

        c.Town(null, 45, 27, "Old Caer", garrison: 9500, built: ["fort"]);
        c.Put(BuiltInMapObjects.LibraryOfEnlightenment, 41, 32);
        c.Put(BuiltInMapObjects.Temple, 53, 31);
        c.Site("artifact.relic", 48, 36, 14000, ["conflux.water-spirit", "academy.naga-queen"]);

        // Clear streams from lake to lake.
        c.River(RiverType.Clear, (31, 15), (37, 19), (40, 22));
        c.River(RiverType.Clear, (65, 15), (60, 19), (57, 22));
        c.River(RiverType.Clear, (11, 40), (18, 47), (21, 53));
        c.River(RiverType.Clear, (85, 40), (78, 47), (75, 53));
        c.River(RiverType.Clear, (29, 53), (34, 47), (36, 43));
        c.River(RiverType.Clear, (67, 53), (62, 47), (60, 43));

        // The king's causeways, still dry.
        c.Road(RoadType.Cobblestone, Dirt, (15, 19), (26, 28), (47, 32));
        c.Road(RoadType.Cobblestone, Dirt, (81, 19), (70, 28), (49, 32));
        c.Road(RoadType.Cobblestone, Dirt, (48, 59), (48, 47), (48, 33));
        c.Road(RoadType.Gravel, ShallowWater, (15, 19), (33, 9), (48, 14), (63, 9), (81, 19));
        c.Road(RoadType.Gravel, ShallowWater, (15, 19), (16, 33), (15, 48), (30, 63), (48, 59));
        c.Road(RoadType.Gravel, ShallowWater, (81, 19), (80, 33), (81, 48), (66, 63), (48, 59));

        c.Scene(Scenes.FallenCity, 48, 32, 11, 7, 11);
        c.Line(["wall.h4", "wall.h3"], 5, (39, 27), (44, 25));
        c.Line(["wall.h4", "wall.h3"], 5, (52, 25), (57, 28));
        c.Scene(Scenes.DrownedCity, 33, 32, 9, 9, 8);
        c.Scene(Scenes.DrownedCity, 63, 32, 9, 9, 8);
        c.Scene(Scenes.DrownedCity, 48, 43, 14, 5, 7);
        c.Scene(Scenes.DrownedCity, 48, 10, 9, 5, 6);
        c.Scene(Scenes.DrownedCity, 10, 40, 7, 7, 6);
        c.Scene(Scenes.DrownedCity, 86, 40, 7, 7, 6);
        c.Redress((33, 41, "backwater.moss-shoal"), (34, 42, "backwater.rockbound-mangrove"));
        c.Scene(Scenes.FallenCity, 16, 52, 8, 6, 7);
        c.Scene(Scenes.FallenCity, 80, 52, 8, 6, 7);
        c.Scene(Scenes.FishingVillage, 22, 18, 6, 5, 7);
        c.Scene(Scenes.FishingVillage, 73, 20, 6, 5, 7);
        c.Scene(Scenes.FishingVillage, 55, 60, 6, 5, 7);
        c.Rows(Scenes.Orchard, 7, 9, 3, 2, 2, 2);
        c.Rows(Scenes.Orchard, 86, 9, 3, 2, 2, 2);
        c.Rows(Scenes.Orchard, 37, 65, 3, 2, 2, 2);
        c.Rows(Scenes.Gardens, 8, 23, 3, 2, 2, 2);
        c.Rows(Scenes.Gardens, 85, 24, 3, 2, 2, 2);
        c.Rows(Scenes.Gardens, 55, 66, 3, 2, 2, 2);

        c.Sign(25, 27, "The King's Causeway. Four miles. Do not stop to look at the windows below.");
        c.Sign(50, 49, "Old Caer lies ahead. If the bells are ringing, the water is rising.");
        c.Quest("the lock-keeper", 48, 17, QuestForms.Resources(Composer.Goods((ResourceType.Lumber, 10), (ResourceType.Ore, 6)),
                "It was my hand on the sluice that night. I can still mend one gate. Give me timber and iron, and take what the water left me.",
                Composer.Gives("amulet-of-the-deep"), Composer.Teaches(1500)),
            "Ten of timber, six of iron. It has to hold this time.", "There. One gate shut. Only three hundred years late.");

        c.Cropland(
            (7, 9, "split"), (11, 11, "pear"), (86, 9, "pear"), (88, 9, "split"),
            (88, 11, "pear"), (90, 11, "split"), (37, 65, "split"), (37, 67, "pear"),
            (31, 63, "lodged"), (12, 59, "fallow"));

        c.Players(3);
        c.Story(
            "The kings of Caer built dams to give their people fields, and the fields fed the greatest realm of its age. Then one night the dams were opened from the inside.",
            "Three towns on the high banks have lived by the lakes ever since. This summer the water is falling. The spires of Old Caer stand clear of the mere, and the causeways are dry.");
        c.ExactSite(BuiltInMapObjects.AbandonedMineId(ResourceType.Mercury), 41, 31);
        c.Lookout(ObjectColour.Blue, (50, 34), (19, 41), (47, 12), (74, 49));

        c.ShrineSchools(1, TownIds.Sylvan, TownIds.Haven, TownIds.Necropolis);
        c.ShrineSchools(2, TownIds.Necropolis);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(2), 49, 12);

        c.Rumours(
            "Look through the blue glass on any shore and you can count the riders at Old Caer.",
            "Fishermen on the great mere throw back anything that wears a ring.",
            "The bells of the Bell Meadows are forty feet down. Nobody has explained who rings them.",
            "Old Caer had a library. The books are dry. That is what frightens people.");
        return c;
    }
}
