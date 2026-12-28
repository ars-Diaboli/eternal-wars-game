using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Mesas and dry riverbeds: three clans at the mouths of a canyon maze, an oasis at its heart.</summary>
internal static partial class Atlas
{
    public static Composer RedCanyons()
    {
        var c = new Composer("The Red Canyons",
            "Three clans camp at the mouths of the red maze. Every canyon leads to the same water, and there is not enough of it.", 96, 64, Wasteland) { FixedPlots = true };

        c.Patches(Rough, 0.34, 11, [Wasteland]);
        c.Patches(Sand, 0.24, 9, [Wasteland]);

        // Mesas, drawn as long tables of rock with canyons left between them.
        c.Border(Rock, 2.6, 0.9);
        c.Band(Rock, 6, [(20, 6), (31, 16), (30, 27)], 0.7);
        c.Band(Rock, 6, [(24, 60), (30, 48), (28, 39)], 0.7);
        c.Band(Rock, 7, [(42, 4), (48, 12), (60, 15), (68, 10)], 0.7);
        c.Band(Rock, 7, [(42, 59), (50, 52), (62, 50), (68, 57)], 0.7);
        c.Band(Rock, 6, [(70, 24), (74, 31), (88, 33)], 0.7);
        c.Band(Rock, 5, [(40, 22), (38, 31), (42, 41)], 0.6);
        c.Band(Rock, 5, [(60, 24), (63, 32), (58, 42)], 0.6);
        c.Blob(Rock, 13, 13, 5, 3.4, 0.6);
        c.Blob(Rock, 14, 51, 5, 3.4, 0.6);
        c.Blob(RockyGround, 80, 32, 13, 6, 0.5, [Wasteland, Sand, Rough]);

        // The oasis.
        c.Blob(Grass, 51, 31, 8, 6.5, 0.5);
        c.Blob(Water, 51, 29, 3.4, 2.2, 0.5);
        c.Tidy();

        // The gates of the maze, wide enough for a road and its guard.
        c.Band(Sand, 4, [(26, 33), (52, 34), (68, 28)], 0.2, [Rock]);
        c.Band(Sand, 4, [(51, 5), (51, 24)], 0.2, [Rock]);
        c.Band(Sand, 4, [(52, 60), (52, 38)], 0.2, [Rock]);
        c.Band(Sand, 4, [(80, 27), (81, 38)], 0.2, [Rock]);

        c.Start(0, "Redhorn Camp", 6, 28, Kits.Steppe, null, [ResourceType.Sulfur], mood: AtmospherePreset.CopperSunset);
        c.Start(1, "Skyrock", 79, 6, Kits.Steppe, null, [ResourceType.Sulfur], mood: AtmospherePreset.CopperSunset);
        c.Start(2, "Dusthollow", 79, 46, Kits.Steppe, null, [ResourceType.Sulfur], mood: AtmospherePreset.CopperSunset);
        c.Region("the Still Water", 51, 34, Kits.Desert, 3, [ResourceType.Gold, ResourceType.Mercury], 0.5, 6, mood: AtmospherePreset.ScorchingSun);
        c.Region("the North Maze", 34, 9, Kits.Canyon, 2, [ResourceType.Crystal, ResourceType.Gold], 0.62);
        c.Region("the South Maze", 35, 54, Kits.Canyon, 2, [ResourceType.Crystal, ResourceType.Gold], 0.62);
        c.Region("the Broken Shelf", 82, 32, Kits.Canyon, 2, [ResourceType.Mercury, ResourceType.Gold], 0.62);
        c.Region("Vulture Flats", 58, 6, Kits.Desert, 1, [ResourceType.Mercury], 0.55, mood: AtmospherePreset.ScorchingSun);
        c.Region("the Dry Fork", 60, 58, Kits.Desert, 1, [ResourceType.Crystal], 0.55, mood: AtmospherePreset.ScorchingSun);
        c.Region("the Ochre Steps", 27, 33, Kits.Canyon, 1, [ResourceType.Mercury], 0.6);

        c.Town("stronghold", 47, 36, "Stillwater", garrison: 6500);
        c.Put(BuiltInMapObjects.FountainOfYouth, 55, 29);
        c.Put(BuiltInMapObjects.Sphinx, 57, 7);
        c.Put(BuiltInMapObjects.Marketplace, 46, 32);
        c.Site("artifact.major", 82, 31, 5000);

        c.Road(RoadType.Gravel, Sand, (9, 34), (27, 33), (50, 42));
        c.Road(RoadType.Gravel, Sand, (82, 12), (67, 18), (51, 22), (50, 42));
        c.Road(RoadType.Gravel, Sand, (82, 52), (66, 44), (50, 42));
        c.Road(RoadType.Dirt, Sand, (9, 34), (16, 20), (24, 4), (34, 9), (51, 7), (72, 5), (82, 12));
        c.Road(RoadType.Dirt, Sand, (9, 34), (16, 44), (22, 58), (35, 54), (52, 59), (72, 58), (82, 52));
        c.Road(RoadType.Dirt, Sand, (82, 12), (80, 26), (81, 38), (82, 52));

        c.Scene(Scenes.DesertCamp, 57, 34, 5, 4, 6);
        c.Scene(Scenes.OrcCamp, 16, 34, 6, 5, 6);
        c.Scene(Scenes.OrcCamp, 74, 14, 6, 5, 6);
        c.Scene(Scenes.OrcCamp, 73, 50, 6, 5, 6);
        c.Scene(Scenes.DesertRuins, 57, 10, 7, 4, 7);
        c.Scene(Scenes.Behemoths, 58, 57, 9, 4, 5);
        c.Scene(Scenes.Behemoths, 84, 36, 7, 4, 4);

        // The irrigation works below Still Water.
        c.Redress(
            (44, 48, "farmyard.authored-dryland-oasis"),
            (42, 44, "farmyard.authored-dryland-melons"),
            (42, 53, "farmyard.authored-dryland-noria"),
            (36, 51, "farmyard.authored-dryland-grove"),
            (40, 44, "relic.authored-dryland-gate"),
            (43, 48, "thicket.authored-dryland-gourd"),
            (44, 42, "relic.authored-dryland-qanat"));
        // The abandoned farms and brick beds of Dry Fork.
        c.Redress(
            (59, 60, "ruins.authored-dryland-granary"),
            (57, 59, "farmyard.authored-dryland-brick"),
            (62, 60, "deadwood.authored-dryland-vine"),
            (56, 59, "deadwood.authored-dryland-plum"),
            (57, 58, "ruins.authored-dryland-wheel"),
            (53, 53, "farmyard.authored-dryland-pack"));
        // A siege abandoned to the red sand.
        c.Redress(
            (37, 17, "ruins.authored-dryland-citadel"),
            (34, 15, "ruins.authored-dryland-ram"),
            (33, 10, "ruins.authored-dryland-pillars"));
        // Sediment, salt pans and wind erosion on the Broken Shelf.
        c.Redress(
            (82, 22, "outcrop.authored-dryland-fan"),
            (78, 31, "outcrop.authored-dryland-ribs"),
            (78, 36, "outcrop.authored-dryland-wash"),
            (78, 32, "outcrop.authored-dryland-salt"));

        c.Sign(24, 34, "Water, one day east. If you meet anyone on the way, there will be less of it.");
        c.Quest("the rainmaker", 60, 5, QuestForms.Resources(Composer.Goods((ResourceType.Mercury, 6)),
                "I can call rain, but not with empty hands. Six flasks of quicksilver, and you will see clouds where no cloud has been for thirty years.",
                Composer.Gives(ResourceType.Gold, 3000), Composer.Sends("conflux.water-spirit", 14)),
            "Six flasks. The sky charges more every year.", "Six. Stand back, and keep your hat on.");

        c.Players(3);
        c.Story(
            "No rain has fallen on the red country for thirty summers. The wells at the canyon mouths are down to mud.",
            "In the middle of the maze lies the Still Water, which has never been dry. Three clans have set out for it on the same morning.");
        c.ExactSite(DepositRules.Id(ResourceType.Gold), 55, 27);
        c.Border(ObjectColour.Red, (51, 20), (44, 37));

        c.ShrineSchools(1, TownIds.Inferno);
        c.ShrineSchools(2, TownIds.Inferno);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(2), 57, 29);

        c.Rumours(
            "The red keymaster pitched his tent north of the oasis. His gate opens the short road along its western rim.",
            "A sphinx sleeps on the Vulture Flats. It is said to snore in riddles.",
            "Bones as long as a street lie at the Dry Fork. Nobody has found what killed it.",
            "The garrison of Stillwater sells water to all three clans, and swords to nobody.");
        return c;
    }
}
