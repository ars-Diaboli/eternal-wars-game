using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>The land itself is a skeleton: a spine of road from town to town, and valleys between stone ribs on both sides of it.</summary>
internal static partial class Atlas
{
    public static Composer DragonsGraveyard()
    {
        var c = new Composer("The Dragon's Graveyard",
            "It fell out of the sky before there were kings, and it was so large that the hills grew over it. Two armies meet between its ribs.", 80, 64, Wasteland) { FixedPlots = true };

        c.Border(Rock, 2, 1.0);
        c.Patches(Rough, 0.15, 9, [Wasteland]);
        c.Patches(CursedLands, 0.12, 10, [Wasteland]);
        c.Patches(Dirt, 0.08, 8, [Wasteland]);

        // The ribs: four pairs, bent towards the tail, open to the spine and to the outer rim.
        foreach (var x in new[] { 25, 35, 45, 55 })
        {
            c.Band(Rock, 3.4, [(x + 1, 26), (x + 2, 20), (x, 14), (x - 4, 9)], 0.45);
            c.Band(Rock, 3.4, [(x - 1, 38), (x - 2, 44), (x, 50), (x + 4, 55)], 0.45);
        }

        c.Blob(CursedLands, 40, 32, 10, 5, 0.6);
        c.Blob(Lava, 40, 15, 3.4, 5, 0.6);
        c.Blob(Lava, 40, 49, 3.4, 5, 0.6);
        c.Blob(Swamp, 11, 11, 7, 6, 0.6);
        c.Blob(Swamp, 69, 53, 7, 6, 0.6);
        c.Tidy();

        c.Start(0, "Tailbone", 8, 37, Kits.Wastes, null, [ResourceType.Mercury], mood: AtmospherePreset.CopperSunset);
        c.Start(1, "Jawbreak", 66, 13, Kits.Wastes, null, [ResourceType.Mercury], mood: AtmospherePreset.CopperSunset);
        c.Region("the Heart", 40, 32, Kits.Bonefield, 4, [ResourceType.Gold], 0.45, 6, size: 0.9, mood: AtmospherePreset.BloodTwilight);
        c.Region("the Upper Lung", 40, 16, Kits.Bonefield, 3, [ResourceType.Gold, ResourceType.Sulfur], 0.52, 6, size: 0.9, mood: AtmospherePreset.EternalEclipse);
        c.Region("the Lower Lung", 40, 48, Kits.Bonefield, 3, [ResourceType.Gold, ResourceType.Sulfur], 0.52, 6, size: 0.9, mood: AtmospherePreset.EternalEclipse);
        c.Region("the Broken Wing", 15, 12, Kits.Cursed, 1, [ResourceType.Crystal, ResourceType.Gold], 0.6, mood: AtmospherePreset.Ashfall);
        c.Region("the Whole Wing", 65, 52, Kits.Cursed, 1, [ResourceType.Crystal, ResourceType.Gold], 0.6, mood: AtmospherePreset.Ashfall);
        c.Region("the Upper Ribs", 54, 21, Kits.Bonefield, 2, [ResourceType.Crystal, ResourceType.Sulfur], 0.55);
        c.Region("the Lower Ribs", 26, 43, Kits.Bonefield, 2, [ResourceType.Crystal, ResourceType.Sulfur], 0.55);

        c.Town("necropolis", 37, 27, "Marrow", garrison: 9000);
        c.Put(BuiltInMapObjects.DragonCity, 43, 28);
        c.Site("artifact.relic", 44, 35, 14000, ["necropolis.bone-dragon", "dragon-utopia.red-dragon"]);
        c.Put(BuiltInMapObjects.WarriorsTomb, 33, 34);
        c.Town(null, 14, 9, "Splinter", garrison: 4000);
        c.Town(null, 63, 50, "Pinion", garrison: 4000);

        c.Road(RoadType.Gravel, (11, 43), (22, 33), (40, 33), (57, 31), (69, 19));
        c.Road(RoadType.Dirt, (11, 43), (12, 27), (16, 14), (30, 6), (50, 6), (69, 19));
        c.Road(RoadType.Dirt, (69, 19), (68, 37), (65, 55), (50, 58), (30, 58), (11, 43));
        c.Road(RoadType.Dirt, (40, 33), (40, 18), (37, 6));
        c.Road(RoadType.Dirt, (40, 33), (40, 46), (43, 58));
        c.Road(RoadType.Dirt, (30, 33), (30, 18));
        c.Road(RoadType.Dirt, (50, 33), (50, 46));

        // The bones that still show.
        c.Landmark("skeleton.elder-dragon", 60, 28, 8);
        c.Landmark("skeleton.coilwyrm", 40, 38, 8);
        c.Scene(Scenes.DragonBones, 30, 17, 5, 9, 6);
        c.Scene(Scenes.DragonBones, 40, 14, 5, 8, 6);
        c.Scene(Scenes.DragonBones, 50, 17, 5, 9, 6);
        c.Scene(Scenes.DragonBones, 30, 47, 5, 9, 6);
        c.Scene(Scenes.DragonBones, 40, 50, 5, 8, 6);
        c.Scene(Scenes.DragonBones, 50, 47, 5, 9, 6);
        c.Scene(Scenes.DragonBones, 40, 32, 16, 5, 7);
        c.Scene(Scenes.Behemoths, 15, 53, 8, 5, 5);
        c.Redress(
            (24, 51, "blight.authored-wild-curse-hazel"),
            (28, 48, "blight.authored-wild-curse-stump"),
            (30, 52, "blight.authored-wild-curse-sloe"),
            (27, 46, "blight.authored-wild-curse-elm"),
            (33, 52, "blight.authored-wild-curse-root"));
        c.Scene(Scenes.Behemoths, 64, 9, 8, 4, 5);
        c.Scene(Scenes.NecropolisOutpost, 34, 27, 6, 4, 5);
        c.Scene(Scenes.DeadVillage, 20, 17, 6, 5, 6);
        c.Scene(Scenes.DeadVillage, 59, 46, 6, 5, 6);
        c.Scene(Scenes.OrcCamp, 18, 43, 5, 5, 5);
        c.Scene(Scenes.OrcCamp, 61, 21, 5, 5, 5);

        c.Sign(23, 35, "You are walking on the spine. Please do not dig.");
        c.Sign(57, 33, "You are walking on the spine. It has been measured. It is still growing.");
        c.Quest("the bone collector", 9, 24, QuestForms.Creatures([new CreatureStack(new CreatureId("necropolis.skeleton"), 25)],
                "I am putting it back together. All of it. I have run out of hands. Bring me twenty-five skeletons, they are not particular about the hours.",
                Composer.Gives("rib-cage"), Composer.Gives(ResourceType.Gold, 2000), Composer.Teaches(1000)),
            "Twenty-five, with their fingers on. It is delicate work.", "Splendid. By spring it will have a neck again.");

        c.Players(2);
        c.Story(
            "Nobody knows what killed it. The oldest songs say that it was tired. The hills have grown over its back, but the ribs still stand out of the ground, and nothing green will live between them.",
            "In Marrow, where its heart was, the dead have begun to sweep the streets. They say they are expecting somebody.");
        c.QuestGate(36, 37, "the heart's threshold", QuestForms.Level(3,
            "The road to Marrow is barred. Only a hero of level 3 or higher may pass between these ribs."));

        c.ShrineSchools(1, TownIds.Necropolis);
        c.ShrineSchools(2, TownIds.Necropolis);
        c.ShrineSchools(3, TownIds.Necropolis, TownIds.Inferno, TownIds.Dungeon);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(3), 44, 28);

        c.Rumours(
            "The gate south of Marrow opens for a seasoned hero. Green riders take the long road round.",
            "Dragons still come here to die. Some of them change their minds, and stay.",
            "At night you can feel the ground lift a little, and settle again. Travellers are told that it is the wind.",
            "Two valleys between the ribs are still warm.");
        return c;
    }
}
