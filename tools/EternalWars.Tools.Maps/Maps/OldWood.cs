using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>One forest from edge to edge: glades, streams and trails, and a heartwood nobody has cut.</summary>
internal static partial class Atlas
{
    public static Composer OldWood()
    {
        var c = new Composer("The Old Wood",
            "A forest without roads, where every trail bends towards the same tree. Three settlements have begun to cut their way to it.", 72, 72, ForestFloor) { FixedPlots = true };

        c.Patches(Grass, 0.16, 9, [ForestFloor]);
        c.Patches(Highlands, 0.07, 9, [ForestFloor]);
        c.Patches(Swamp, 0.05, 7, [ForestFloor]);

        // Glades.
        c.Blob(Grass, 36, 33, 8, 7, 0.5);
        c.Blob(Grass, 11, 14, 8, 7, 0.5);
        c.Blob(Grass, 60, 17, 8, 7, 0.5);
        c.Blob(Grass, 35, 62, 9, 6, 0.5);

        // Meres and mossy cliffs.
        c.Blob(Water, 24, 24, 4, 3, 0.6);
        c.Blob(Water, 50, 41, 4.4, 3, 0.6);
        c.Blob(Water, 13, 46, 3.6, 3, 0.6);
        c.Blob(Rock, 36, 8, 8, 4, 0.7);
        c.Blob(Rock, 8, 62, 7, 5, 0.7);
        c.Blob(Rock, 65, 58, 6, 6, 0.7);
        c.Blob(Rock, 22, 38, 3.4, 5, 0.7);
        c.Blob(Rock, 52, 28, 4, 3, 0.7);
        c.Rim(Grass, Water, 1.4, null, 0.9);
        c.Blob(Swamp, 12, 45, 8, 7, 0.7, [ForestFloor, Grass, Highlands]);
        c.Tidy();

        c.Start(0, "Mossgate", 8, 9, Kits.Woodland, null, [ResourceType.Crystal], 0.6, mood: AtmospherePreset.SunlitCanopy);
        c.Start(1, "Fernhollow", 57, 11, Kits.Woodland, null, [ResourceType.Crystal], 0.6, mood: AtmospherePreset.SunlitCanopy);
        c.Start(2, "Alderstead", 32, 56, Kits.Woodland, null, [ResourceType.Crystal], 0.6, mood: AtmospherePreset.SunlitCanopy);
        c.Region("the Heartwood", 36, 34, Kits.Woodland, 4, [ResourceType.Gold], 0.62, 6, mood: AtmospherePreset.EnchantedTwilight);
        c.Region("the Stag Hills", 34, 21, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Sulfur, ResourceType.Mercury], 0.7, mood: AtmospherePreset.AncientWoodland);
        c.Region("Witchmere", 11, 38, Kits.Marsh, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.7, mood: AtmospherePreset.WillOWisps);
        c.Region("the Hollow Oaks", 61, 39, Kits.Woodland, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.72, mood: AtmospherePreset.AncientWoodland);

        c.River(RiverType.Clear, (36, 13), (29, 18), (25, 23));
        c.River(RiverType.Clear, (23, 27), (28, 33), (40, 44), (48, 41));
        c.River(RiverType.Clear, (52, 43), (56, 54), (50, 71));
        c.River(RiverType.Clear, (14, 48), (20, 58), (18, 71));

        c.Put(BuiltInMapObjects.TreeOfKnowledge, 36, 31);
        c.Put(BuiltInMapObjects.FaerieRing, 32, 35);
        c.Put(BuiltInMapObjects.FountainOfYouth, 40, 35);
        c.Site("artifact.relic", 36, 28, 13000, ["sylvan.fire-bird", "sylvan.treant"]);
        c.Put(BuiltInMapObjects.WitchHut, 9, 41);
        c.Put(BuiltInMapObjects.ForestGlen, 60, 42);
        c.Town("sylvan", 59, 30, "Hollow Oak", garrison: 4500);
        c.Town("swamp-bestiary", 4, 28, "Mere End", garrison: 4500);
        c.Town("sylvan", 30, 14, "Staghall", garrison: 4500);

        c.Road(RoadType.Gravel, (11, 15), (20, 19), (33, 22), (49, 20), (60, 17));
        c.Road(RoadType.Dirt, (11, 15), (12, 27), (8, 35), (12, 51), (22, 63), (35, 62));
        c.Road(RoadType.Gravel, (60, 17), (57, 28), (62, 37), (58, 50), (48, 62), (35, 62));
        c.Road(RoadType.Dirt, (33, 22), (36, 33), (35, 47), (35, 62));
        c.Road(RoadType.Dirt, (8, 35), (20, 31), (36, 33), (46, 35), (62, 37));

        c.Scene(Scenes.Woodcutters, 20, 11, 6, 5, 7);
        c.Scene(Scenes.Woodcutters, 48, 13, 6, 5, 7);
        c.Redress(
            (46, 13, "thicket.authored-wild-under-brash"),
            (46, 16, "thicket.authored-wild-under-fern"),
            (39, 14, "thicket.authored-wild-under-bole"),
            (43, 15, "thicket.authored-wild-under-bracken"),
            (46, 14, "thicket.authored-wild-under-stool"));
        c.Scene(Scenes.Woodcutters, 45, 64, 6, 5, 7);
        c.Scene(Scenes.SylvanGrove, 36, 38, 9, 6, 8);
        c.Scene(Scenes.SylvanGrove, 63, 46, 6, 5, 5);
        c.Scene(Scenes.FishingVillage, 14, 42, 6, 4, 5);

        c.Sign(33, 26, "This far and no farther. The Heartwood remembers every axe.");
        c.Quest("the green lady", 27, 47, QuestForms.Resources(Composer.Goods((ResourceType.Lumber, 14)),
                "They cut my sisters and stacked them by the road. Bring them back to me, all of them, and I will lend you mine that still walk.",
                Composer.Sends("sylvan.druid", 4), Composer.Teaches(800)),
            "Fourteen loads. I counted them when they fell.", "Lay them down gently. Yes. Like that.");

        c.Players(3);
        c.Story(
            "Your grandparents were told to take only the fallen wood. Your parents were told not to go too deep. Nobody has told you anything.",
            "The trails all bend one way now, towards the Heartwood. The other settlements have noticed it too.");
        c.ExactSite(BuiltInMapObjects.AbandonedMineId(ResourceType.Lumber), 24, 53);
        c.Border(ObjectColour.Green, (47, 30), (37, 30));

        c.ShrineSchools(1, TownIds.Sylvan);
        c.ShrineSchools(2, TownIds.Sylvan);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 36, 40);

        c.Rumours(
            "East of the green gate, the keymaster keeps a tent among the oaks. The old sawmill lies far to the south.",
            "A tree in the Heartwood answers questions. It takes its time.",
            "Lights over the Witchmere are not lanterns. Do not follow them, unless they follow you first.",
            "The stags in the hills have started to stand guard in pairs.");
        return c;
    }
}
