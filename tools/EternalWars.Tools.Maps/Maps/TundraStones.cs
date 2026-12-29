using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Five herding clans on the open tundra around a field of standing stones, each with a stone of its own on the inner ring.</summary>
internal static partial class Atlas
{
    public static Composer TundraStones()
    {
        var c = new Composer("The Singing Stones",
            "Five clans follow the herds across the tundra, and every fifth winter they meet at the stones to share out the land. This is the fifth winter.", 96, 96, Tundra) { FixedPlots = true };

        c.Border(Rock, 2, 1.0);
        c.Patches(Dirt, 0.1, 9, [Tundra]);
        c.Patches(Highlands, 0.12, 11, [Tundra]);
        c.Patches(Snow, 0.12, 12, [Tundra]);
        c.Blob(Snow, 48, 2, 44, 9, 0.6, [Tundra, Highlands, Dirt]);

        // Low ridges between the clans' grounds, a frozen sea along the southern edge.
        c.Band(Rock, 4.6, [(66, 25), (71, 17), (76, 9)], 0.8);
        c.Band(Rock, 4.6, [(74, 57), (83, 60), (92, 62)], 0.8);
        c.Band(Rock, 4.6, [(48, 75), (47, 84), (49, 93)], 0.8);
        c.Band(Rock, 4.6, [(22, 57), (13, 60), (4, 62)], 0.8);
        c.Band(Rock, 4.6, [(30, 25), (25, 17), (20, 9)], 0.8);
        c.Blob(Ice, 88, 86, 11, 12, 0.5);
        c.Blob(Ice, 8, 86, 11, 12, 0.5);
        c.Blob(Water, 90, 89, 6, 6, 0.5);
        c.Blob(Water, 6, 89, 6, 6, 0.5);

        // The field of stones: a disc of cut turf with a mere to the north and south of the way through.
        c.Blob(StoneCircles, 48, 47, 17, 16, 0.35);
        c.Blob(Water, 37, 40, 3.4, 2.4, 0.6);
        c.Blob(Water, 59, 55, 3.4, 2.4, 0.6);
        foreach (var (x, y) in new[] { (63, 30), (72, 53), (48, 72), (24, 53), (33, 30) })
        {
            c.Blob(StoneCircles, x, y, 6, 5, 0.5, [Tundra, Dirt, Highlands, Snow]);
        }

        c.Tidy();

        ResourceType[] one = [ResourceType.Mercury];
        c.Start(0, "Reindeer Ford", 45, 5, Kits.TundraLand, null, one, mood: AtmospherePreset.CrystalDaylight);
        c.Start(1, "Eagle Moot", 79, 28, Kits.TundraLand, null, one, mood: AtmospherePreset.AutumnChill);
        // Leave the track west of the dwelling open to the clan's northern mines.
        c.KeepApproach(75, 33);
        c.KeepApproach(75, 34);
        c.Start(2, "Sealskin Bay", 66, 74, Kits.TundraLand, null, one, mood: AtmospherePreset.FrozenWinds);
        c.Start(3, "Whitefox", 23, 74, Kits.TundraLand, null, one, mood: AtmospherePreset.FrozenWinds);
        c.Start(4, "Drumhollow", 11, 28, Kits.TundraLand, null, one, mood: AtmospherePreset.AutumnChill);
        c.Region("the Singing Stones", 48, 48, Kits.StoneRings, 4, [ResourceType.Gold, ResourceType.Gold], 0.5, 6, mood: AtmospherePreset.NorthernLights);
        ResourceType[] far = [ResourceType.Gold, ResourceType.Crystal, ResourceType.Sulfur];
        c.Region("the First Stone", 63, 30, Kits.StoneRings, 2, far, 0.58, size: 0.8, mood: AtmospherePreset.PolarTwilight);
        c.Region("the Second Stone", 72, 53, Kits.StoneRings, 2, far, 0.58, size: 0.8, mood: AtmospherePreset.PolarTwilight);
        c.Region("the Third Stone", 48, 72, Kits.StoneRings, 2, far, 0.58, size: 0.8, mood: AtmospherePreset.PolarTwilight);
        c.Region("the Fourth Stone", 24, 53, Kits.StoneRings, 2, far, 0.58, size: 0.8, mood: AtmospherePreset.PolarTwilight);
        c.Region("the Fifth Stone", 33, 30, Kits.StoneRings, 2, far, 0.58, size: 0.8, mood: AtmospherePreset.PolarTwilight);

        c.Town(null, 45, 42, "Mootmark", garrison: 8000);
        c.Put(BuiltInMapObjects.StarAxis, 43, 52);
        c.Put(BuiltInMapObjects.DreamTeacher, 54, 42);
        c.Site("artifact.relic", 52, 51, 14000, ["conflux.magic-elemental", "conflux.storm-elemental"]);

        // A trail from every clan to the moot, and the herders' trail that joins them all.
        c.Road(RoadType.Gravel, (48, 12), (49, 26), (48, 47));
        c.Road(RoadType.Gravel, (82, 34), (68, 41), (48, 47));
        c.Road(RoadType.Gravel, (69, 80), (61, 64), (48, 47));
        c.Road(RoadType.Gravel, (26, 80), (35, 64), (48, 47));
        c.Road(RoadType.Gravel, (14, 34), (28, 41), (48, 47));
        c.Road(RoadType.Dirt, (48, 12), (63, 30), (82, 34), (72, 53), (69, 80), (48, 72), (26, 80), (24, 53), (14, 34), (33, 30), (48, 12));

        c.Landmark("ruins.art-landmark-old-council", 48, 45, 8);
        c.Landmark("ruins.art-landmark-crown-of-stones", 40, 47, 8);
        c.Landmark("ruins.art-landmark-tumbled-henge", 55, 47, 8);
        foreach (var (x, y) in new[] { (63, 30), (72, 53), (48, 72), (24, 53), (33, 30) })
        {
            c.Landmark("rock.art-landmark-tall-watch", x, y, 6);
            c.Scene(Scenes.StoneCouncil, x, y, 6, 5, 4);
        }

        c.Scene(Scenes.StoneCouncil, 48, 48, 13, 12, 9, 2);
        c.Scene(Scenes.TundraCamp, 39, 12, 6, 5, 7);
        c.Scene(Scenes.TundraCamp, 86, 40, 6, 5, 7);
        c.Scene(Scenes.TundraCamp, 76, 82, 6, 5, 7);
        c.Scene(Scenes.TundraCamp, 19, 82, 6, 5, 7);
        c.Scene(Scenes.TundraCamp, 9, 40, 6, 5, 7);
        c.Scene(Scenes.MammothFall, 58, 11, 5, 4, 3);
        c.Scene(Scenes.MammothFall, 86, 23, 5, 5, 3);
        c.Scene(Scenes.MammothFall, 57, 86, 5, 4, 3);
        c.Scene(Scenes.MammothFall, 39, 87, 5, 4, 3);
        c.Scene(Scenes.MammothFall, 8, 23, 5, 5, 3);

        // The old approach to the moot, with a burial mound to the east.
        c.Redress(
            (54, 35, "relic.authored-regional-moot-avenue"),
            (68, 32, "relic.authored-regional-moot-cairn"),
            (55, 37, "relic.authored-regional-moot-monolith"),
            (54, 34, "relic.authored-regional-moot-basin"));

        // The winter camp, its stores and drying racks.
        c.Redress(
            (77, 44, "farmyard.authored-fell-camp"),
            (83, 41, "farmyard.authored-fell-platform"),
            (79, 40, "farmyard.authored-fell-hide"),
            (82, 45, "farmyard.authored-fell-herbs"),
            (81, 40, "farmyard.authored-fell-peat"));
        // The abandoned defences of the west camp.
        c.Redress(
            (5, 38, "ruins.authored-fell-fort"),
            (7, 40, "ruins.authored-fell-palisade"),
            (10, 39, "ruins.authored-fell-hearth"));
        // Surveyors test the stones at the moot.
        c.Redress(
            (52, 54, "farmyard.authored-fell-survey"),
            (50, 50, "relic.authored-fell-trays"),
            (44, 40, "relic.authored-fell-polygon"),
            (51, 49, "relic.authored-fell-slab"),
            (52, 48, "outcrop.authored-fell-lichen"));
        // Thaw exposes stone stripes among the low shrubs.
        c.Redress(
            (38, 15, "outcrop.authored-fell-slump"),
            (37, 17, "outcrop.authored-fell-stripe"),
            (39, 11, "thicket.authored-fell-birch"),
            (38, 14, "thicket.authored-fell-juniper"),
            (42, 17, "thicket.authored-fell-crowberry"));

        c.Sign(51, 29, "To the moot. Leave your weapons at the First Stone. Leave a man to watch them.");
        c.Sign(33, 41, "Five stones, five clans, five winters. Count again on the way out.");
        c.Quest("the lost herd", 48, 79, QuestForms.Creatures([new CreatureStack(new CreatureId("neutral.wolf"), 12)],
                "Wolves took my herd, so I shall herd wolves. Bring me a dozen, half tame. I know a song they like.",
                Composer.Gives("war-drum"), Composer.Gives(ResourceType.Gold, 2000)),
            "A dozen wolves. Fewer will not pull the sledge, more will eat it.", "Look at them. They are humming along already.");

        c.Players(5);
        c.Story(
            "Every fifth winter the clans bring their quarrels to the Singing Stones, and the stones decide. They have never been wrong, and they have never been asked twice.",
            "This winter the stones are silent. Five clans stand around them in the snow, and each one says it heard its own name.");
        c.ExactSite(BuiltInMapObjects.AstrologersTower, 63, 39);
        c.Challenge(47, 53, "the silent moot", new QuestionAction(
            "Twelve wolf riders stand for the five clans. Will you fight them for the moot's purse of 2,000 gold?",
            [
                new EventAnswer("Fight for the purse", [
                    new BattleAction([new CreatureStack(new CreatureId("stronghold.wolf-rider"), 12)]),
                    Composer.Gives(ResourceType.Gold, 2000), new RemoveCellAction()]),
                new EventAnswer("Leave the field", []),
            ]));

        c.ShrineSchools(1, TownIds.Academy, TownIds.Academy, TownIds.Academy, TownIds.Academy, TownIds.Academy);
        c.ShrineSchools(2, TownIds.Dungeon, TownIds.Academy, TownIds.Inferno, TownIds.Necropolis, TownIds.Dungeon);
        c.ShrineSchools(3, TownIds.Haven, TownIds.Academy, TownIds.Necropolis);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 51, 51);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(2), 42, 51);

        c.Rumours(
            "Stand just south of the crossed swords below Mootmark to challenge the riders. The astrologer watches from the east.",
            "Put your ear to the First Stone at noon. Then do not tell anybody what it said.",
            "The mammoths still come to the old grounds, though there is nobody left to hunt them. There is nobody left who tried.",
            "Mootmark belongs to no clan. That is why everybody wants it.");
        return c;
    }
}
