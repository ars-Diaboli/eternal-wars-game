using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Four forts on the slopes of one volcano; lava runs down between them and the best of everything lies inside the crater.</summary>
internal static partial class Atlas
{
    public static Composer CinderCaldera()
    {
        var c = new Composer("Cinder Caldera",
            "Four forts stand on the slopes of Old Morrow. The mountain has been quiet for a hundred years, and it is tired of being quiet.", 72, 72, Lava) { FixedPlots = true };

        c.Patches(Wasteland, 0.38, 11, [Lava]);
        c.Patches(RockyGround, 0.10, 8, [Lava]);
        c.Border(Rock, 1.8, 1.0);

        // The cone: a wall of rock, a floor of lava and ash inside, and four breaches in the wall.
        c.Blob(Rock, 36, 36, 17, 16.5, 0.35);
        c.Blob(Lava, 36, 36, 12, 11.5, 0.3);
        c.Tidy();
        c.Band(Lava, 4.4, [(36, 16), (36, 27)], 0.1, [Rock]);
        c.Band(Lava, 4.4, [(36, 56), (36, 45)], 0.1, [Rock]);
        c.Band(Lava, 4.4, [(16, 36), (27, 36)], 0.1, [Rock]);
        c.Band(Lava, 4.4, [(56, 36), (45, 36)], 0.1, [Rock]);

        c.Start(0, "Ashgate", 5, 5, Kits.LavaLand, null, [ResourceType.Sulfur], mood: AtmospherePreset.VolcanicTwilight);
        c.Start(1, "Slagfort", 60, 5, Kits.LavaLand, null, [ResourceType.Sulfur], mood: AtmospherePreset.VolcanicTwilight);
        c.Start(2, "Emberhold", 60, 57, Kits.LavaLand, null, [ResourceType.Sulfur], mood: AtmospherePreset.VolcanicTwilight);
        c.Start(3, "Clinker Rock", 5, 57, Kits.LavaLand, null, [ResourceType.Sulfur], mood: AtmospherePreset.VolcanicTwilight);
        c.Region("the Crater", 36, 38, Kits.LavaLand, 4, [ResourceType.Gold, ResourceType.Gold], 0.45, 6, mood: AtmospherePreset.Eruption);
        c.Region("the North Slope", 36, 12, Kits.Wastes, 2, [ResourceType.Gold, ResourceType.Crystal], 0.62, mood: AtmospherePreset.Ashfall);
        c.Region("the South Slope", 36, 65, Kits.Wastes, 2, [ResourceType.Gold, ResourceType.Crystal], 0.62, mood: AtmospherePreset.Ashfall);
        c.Region("the West Slope", 9, 36, Kits.LavaLand, 2, [ResourceType.Mercury, ResourceType.Crystal], 0.62, mood: AtmospherePreset.Ashfall);
        c.Region("the East Slope", 63, 36, Kits.LavaLand, 2, [ResourceType.Mercury, ResourceType.Crystal], 0.62, mood: AtmospherePreset.Ashfall);

        c.River(RiverType.Lava, (20, 20), (14, 25), (1, 24));
        c.River(RiverType.Lava, (52, 20), (58, 25), (70, 24));
        c.River(RiverType.Lava, (20, 52), (14, 47), (1, 48));
        c.River(RiverType.Lava, (52, 52), (58, 47), (70, 48));

        c.Put(BuiltInMapObjects.DragonCity, 35, 33);
        c.Put(BuiltInMapObjects.SacrificialAltar, 31, 40);
        c.Site("artifact.relic", 41, 39, 14000);
        c.Town("inferno", 33, 5, "Cinderwatch", garrison: 4500);
        c.Town("inferno", 33, 57, "Smoulder", garrison: 4500);

        c.Road(RoadType.Gravel, (8, 11), (22, 12), (36, 11), (50, 12), (63, 11), (63, 24), (64, 36), (63, 48), (63, 63), (50, 66), (36, 63), (22, 66), (8, 63), (8, 48),
            (8, 36), (8, 24), (8, 11));
        // The roads end at the breaches. Inside, the relic is more than three days from every fort.
        c.Road(RoadType.Dirt, (36, 11), (36, 22));
        c.Road(RoadType.Dirt, (36, 63), (36, 50));
        c.Road(RoadType.Dirt, (8, 36), (22, 36));
        c.Road(RoadType.Dirt, (64, 36), (50, 36));

        c.Landmark("volcano.large", 28, 28, 9);
        c.Landmark("volcano.medium", 40, 41, 9);
        c.Landmark("ruins.art-landmark-ember-chapel", 9, 31, 12);
        c.Landmark("ruins.art-landmark-broken-caldera", 62, 31, 12);
        c.Landmark("ruins.art-landmark-burnt-orchard", 62, 41, 12);
        c.Landmark("ruins.art-landmark-brimstone-spring", 9, 41, 12);
        c.Scene(Scenes.InfernoWorks, 19, 8, 6, 4, 6);
        c.Scene(Scenes.InfernoWorks, 52, 8, 6, 4, 6);
        c.Scene(Scenes.InfernoWorks, 19, 62, 6, 4, 6);
        c.Scene(Scenes.InfernoWorks, 52, 62, 6, 4, 6);
        c.Scene(Scenes.DragonBones, 36, 31, 9, 6, 4);

        // A cooling tongue of basalt below the sulfur vents.
        c.Redress(
            (29, 42, "thicket.authored-wild-lava-snag"),
            (25, 43, "thicket.authored-wild-lava-drift"),
            (38, 37, "outcrop.authored-regional-lava-pipes"),
            (38, 39, "outcrop.authored-regional-lava-flow"),
            (38, 35, "outcrop.authored-regional-lava-sulfur"),
            (39, 34, "outcrop.authored-regional-lava-bomb"));

        c.Sign(37, 17, "Old Morrow. Those who go in are asked to leave their purses with the guard. They will not need them.");
        c.Quest("the mountain's price", 58, 33, QuestForms.Resources(Composer.Goods((ResourceType.Sulfur, 8)),
                "The mountain is hungry. Feed it, and it will know your name. That is better than you think.",
                Composer.Sends("inferno.hell-hound", 16), Composer.Teaches(1000)),
            "Eight loads of sulfur. Do you hear it rumble? That is not the wind.", "Pour it in, and do not look down.");

        c.Players(4);
        c.Story(
            "A hundred years ago Old Morrow swallowed a dragon city whole. The gold went down with it.",
            "This spring the crater wall broke in four places. From the forts on the slopes you can see something shine inside.");
        c.News(8, "The ground shook in the night. Ash falls on the slopes, and the lava in the riverbeds runs faster than it did last week.");
        c.ExactSite(DepositRules.Id(ResourceType.Sulfur), 33, 40);
        c.Lookout(ObjectColour.Red, (36, 40), (37, 16), (56, 39), (34, 54), (10, 37));

        c.ShrineSchools(1, TownIds.Inferno);
        c.ShrineSchools(2, TownIds.Inferno, TownIds.Inferno);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 40, 39);

        c.Rumours(
            "Each slope has a red window. Watch the crater through it before you send your miners in.",
            "The dragons in the crater are not dead. They are waiting for the mountain to finish.",
            "Cinderwatch and Smoulder were built to watch the mountain. Now they watch each other.",
            "Sulfur is cheap here. Cold water is not.");
        return c;
    }
}
