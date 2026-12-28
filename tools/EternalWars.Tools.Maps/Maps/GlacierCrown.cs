using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>A ring of peaks round a frozen lake, with three passes in and an old college out on the ice.</summary>
internal static partial class Atlas
{
    public static Composer GlacierCrown()
    {
        var c = new Composer("Glacier Crown",
            "Three snowbound valleys, one ring of peaks, and a frozen lake inside it where the lights of a dead college still burn.", 80, 80, Snow) { FixedPlots = true };

        c.Border(Rock, 2.2, 1.0);
        c.Patches(Tundra, 0.14, 10, [Snow]);
        c.Patches(Highlands, 0.05, 8, [Snow]);

        // The crown: a ring of rock with the lake inside.
        c.Blob(Rock, 40, 40, 23, 22, 0.3);
        c.Blob(Snow, 40, 40, 17.5, 17, 0.3);
        c.Blob(Ice, 40, 40, 13.5, 13, 0.4);
        c.Blob(Water, 33, 45, 2.6, 2, 0.5);
        c.Blob(Water, 48, 34, 2.6, 2, 0.5);

        // Spurs between the valleys.
        c.Band(Rock, 5, [(12, 34), (18, 30), (22, 24)], 0.7);
        c.Band(Rock, 5, [(68, 34), (62, 30), (58, 24)], 0.7);
        c.Band(Rock, 5, [(40, 74), (39, 66), (40, 60)], 0.7);
        c.Blob(Ice, 9, 24, 5, 4, 0.6);
        c.Blob(Ice, 71, 24, 5, 4, 0.6);
        c.Blob(Ice, 40, 71, 6, 4, 0.6, [Snow, Tundra]);
        c.Tidy();

        // Three passes, and the way round the outside.
        c.Band(Snow, 4.6, [(40, 14), (40, 28)], 0.1, [Rock]);
        c.Band(Snow, 4.6, [(16, 56), (29, 48)], 0.1, [Rock]);
        c.Band(Snow, 4.6, [(64, 56), (51, 48)], 0.1, [Rock]);
        c.Band(Snow, 4.2, [(28, 10), (14, 24), (9, 40), (11, 56)], 0.1, [Rock]);
        c.Band(Snow, 4.2, [(52, 10), (66, 24), (71, 40), (69, 56)], 0.1, [Rock]);
        c.Band(Snow, 4.2, [(18, 68), (40, 70), (62, 68)], 0.1, [Rock]);

        c.Start(0, "Northwatch", 37, 3, Kits.Snowfield, null, [ResourceType.Crystal], mood: AtmospherePreset.CrystalDaylight);
        c.Start(1, "Hoarfrost", 8, 57, Kits.Snowfield, null, [ResourceType.Crystal], mood: AtmospherePreset.CrystalDaylight);
        c.Start(2, "Palewater", 65, 57, Kits.Snowfield, null, [ResourceType.Crystal], mood: AtmospherePreset.CrystalDaylight);
        c.Region("the Mirror", 40, 42, Kits.Glacier, 4, [ResourceType.Gold, ResourceType.Gold], 0.5, 6, mood: AtmospherePreset.NorthernLights);
        c.Region("the Wolfwalk", 8, 28, Kits.TundraLand, 2, [ResourceType.Gold, ResourceType.Sulfur, ResourceType.Mercury], 0.62, mood: AtmospherePreset.FrozenWinds);
        c.Region("the Icefall", 72, 28, Kits.Glacier, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.62, mood: AtmospherePreset.FrozenWinds);
        c.Region("the Long Dark", 40, 71, Kits.Glacier, 2, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Sulfur], 0.62, mood: AtmospherePreset.PolarTwilight);

        c.Town("academy", 37, 33, "The Star College", garrison: 9000, troops: ["academy.gargoyle", "academy.mage", "academy.naga"]);
        c.Put(BuiltInMapObjects.LibraryOfEnlightenment, 32, 38);
        c.Put(BuiltInMapObjects.FountainOfMagic, 46, 41);

        c.Road(RoadType.Gravel, Ice, (40, 9), (40, 21), (40, 39));
        c.Road(RoadType.Gravel, Ice, (11, 63), (23, 52), (40, 39));
        c.Road(RoadType.Gravel, Ice, (68, 63), (57, 52), (40, 39));
        c.Road(RoadType.Dirt, Snow, (40, 9), (24, 13), (9, 30), (9, 46), (11, 63));
        c.Road(RoadType.Dirt, Snow, (40, 9), (56, 13), (71, 30), (71, 46), (68, 63));
        c.Road(RoadType.Dirt, Snow, (11, 63), (26, 69), (40, 71), (54, 69), (68, 63));

        c.Landmark("ruins.art-landmark-frost-gate", 40, 47);
        c.Landmark("ruins.art-landmark-polar-crown", 47, 45);
        c.Landmark("rock.art-landmark-calving-cathedral", 34, 31, 8);
        c.Landmark("ruins.art-landmark-winter-jaws", 31, 43, 8);
        c.Scene(Scenes.WinterVillage, 47, 13, 6, 4, 6);
        c.Scene(Scenes.WinterVillage, 20, 62, 6, 4, 6);
        c.Scene(Scenes.WinterVillage, 60, 62, 6, 4, 6);
        c.Scene(Scenes.AcademyOutpost, 45, 36, 7, 7, 6);
        c.Scene(Scenes.IceWorks, 71, 22, 5, 4, 4);
        c.Scene(Scenes.IceWorks, 40, 73, 6, 3, 4);
        c.Scene(Scenes.MammothFall, 9, 22, 5, 5, 4);

        // A broken glacier front and the last fishing camp beyond the pass.
        c.Redress(
            (35, 39, "outcrop.authored-wild-ice-serac"),
            (39, 42, "outcrop.authored-wild-ice-sastrugi"),
            (40, 41, "outcrop.authored-wild-ice-snag"),
            (38, 44, "outcrop.authored-wild-ice-fault"),
            (34, 43, "outcrop.authored-wild-ice-table"),
            (51, 37, "outcrop.authored-regional-ice-lead"),
            (51, 35, "outcrop.authored-regional-ice-curtain"),
            (72, 23, "relic.authored-regional-ice-freight"),
            (51, 38, "outcrop.authored-regional-ice-cavern"),
            (53, 36, "outcrop.authored-regional-ice-moulin"),
            (72, 25, "relic.authored-regional-ice-shelter"));

        c.Sign(42, 17, "The Crown Pass. Closed from the first snow to the last thaw. There has been no thaw.");
        c.Quest("the last student", 40, 75, QuestForms.Resources(Composer.Goods((ResourceType.Crystal, 8)),
                "I was sent out for lamp crystals. When I came back the lake was ice and the college was silent. Help me finish the errand.",
                Composer.Gives(ResourceType.Gold, 2000), Composer.Gives("talisman-of-mana"), Composer.Teaches(1000)),
            "Eight crystals were on the list. I still have the list.", "All eight! My master will be so pleased.");

        c.Players(3);
        c.Story(
            "The Star College stood on an island in the lake. One winter the lake froze, and it did not melt that spring, nor in any spring after.",
            "This year the lights are seen again above the peaks. Three valleys have each sent an army to learn who lit them.");
        c.ExactSite(DepositRules.Id(ResourceType.Crystal), 46, 43);
        c.Border(ObjectColour.Blue, (42, 43), (8, 25));

        c.ShrineSchools(1, TownIds.Haven, TownIds.Academy);
        c.ShrineSchools(2, TownIds.Academy, TownIds.Haven);
        c.ShrineSchools(3, TownIds.Academy, TownIds.Academy, TownIds.Academy, TownIds.Dungeon, TownIds.Sylvan);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(2), 42, 40);

        c.Rumours(
            "The blue keymaster camps beside the Star College. His key opens the western pass.",
            "The masters of the Star College are still at their desks. They have not moved in eighty years.",
            "Mammoths go to the Wolfwalk to die. The wolves know it.",
            "On the clearest nights a bell rings under the ice.");
        return c;
    }
}
