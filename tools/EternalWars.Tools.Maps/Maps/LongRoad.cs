using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>One caravan road, four lands long: dunes, dry steppe, grass and snow foothills, two allies at either end.</summary>
internal static partial class Atlas
{
    public static Composer LongRoad()
    {
        var c = new Composer("The Long Road",
            "From the dunes to the snowline runs one road, a hundred and forty miles of it. Two alliances each hold half, and each wants the other half.", 144, 40, Grass) { FixedPlots = true };

        // West to east: sand, steppe, grass, highland, snow.
        c.Blob(Sand, 4, 20, 42, 40, 0.22);
        c.Blob(Rough, 54, 20, 20, 40, 0.22, [Grass]);
        c.Blob(Snow, 142, 20, 36, 40, 0.22);
        c.Rim(Highlands, Snow, 9, [Grass], 0.7);
        c.Patches(Dirt, 0.16, 8, [Grass, Rough]);
        c.Patches(Wasteland, 0.14, 8, [Sand]);
        c.Patches(Tundra, 0.16, 8, [Snow]);
        c.Border(Rock, 2, 1.1);

        // Hills and waters the road has to go round, in turn above and below it.
        c.Blob(Rock, 29, 9, 6, 6, 0.7);
        c.Blob(Rock, 32, 33, 6, 4, 0.7);
        c.Blob(Rock, 62, 8, 7, 5, 0.7);
        c.Blob(Rock, 60, 32, 6, 4, 0.7);
        c.Blob(Water, 72, 21, 5, 4, 0.5);
        c.Blob(Rock, 84, 8, 6, 5, 0.7);
        c.Blob(Rock, 83, 33, 7, 4, 0.7);
        c.Blob(Rock, 114, 8, 6, 6, 0.7);
        c.Blob(Rock, 112, 33, 6, 4, 0.7);
        c.Blob(Water, 20, 26, 3, 2, 0.5);
        c.Rim(Grass, Water, 2.6, [Sand], 0.5);
        c.Blob(Ice, 124, 26, 5, 3, 0.5);
        c.Tidy();

        c.Start(0, "Sundial", 14, 14, Kits.Desert, null, [ResourceType.Sulfur], mood: AtmospherePreset.ScorchingSun);
        c.Start(1, "Halfway Wells", 40, 14, Kits.Steppe, null, [ResourceType.Sulfur], mood: AtmospherePreset.CopperSunset);
        c.Start(2, "Millbrook", 97, 14, Kits.Farmland, null, [ResourceType.Sulfur], mood: AtmospherePreset.AutumnChill);
        c.Start(3, "Snowline", 123, 14, Kits.Snowfield, null, [ResourceType.Sulfur], mood: AtmospherePreset.CrystalDaylight);
        c.Region("the Toll Lake", 72, 27, Kits.Farmland, 3, [ResourceType.Gold, ResourceType.Gold], 0.52, 6);
        c.Region("the Upper Pastures", 73, 8, Kits.Highland, 2, [ResourceType.Crystal, ResourceType.Mercury], 0.62);
        c.Region("the Salt Pans", 3, 20, Kits.Desert, 2, [ResourceType.Mercury, ResourceType.Crystal], 0.55, size: 0.8, mood: AtmospherePreset.ScorchingSun);
        c.Region("the White Edge", 140, 20, Kits.Snowfield, 2, [ResourceType.Mercury, ResourceType.Crystal], 0.6, size: 0.8, mood: AtmospherePreset.PolarTwilight);
        c.Region("the Painted Dunes", 31, 20, Kits.Desert, 1, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Crystal], 0.55, size: 0.9, mood: AtmospherePreset.Sandstorm);
        c.Region("the Dog Hills", 58, 20, Kits.Canyon, 2, [ResourceType.Mercury, ResourceType.Crystal], 0.6);
        c.Region("the Sheepwalk", 87, 20, Kits.Highland, 2, [ResourceType.Mercury, ResourceType.Crystal], 0.6);
        c.Region("the Cold Foothills", 112, 20, Kits.TundraLand, 1, [ResourceType.Gold, ResourceType.Mercury, ResourceType.Crystal], 0.6, size: 0.9, mood: AtmospherePreset.FrozenWinds);

        c.Town("haven", 69, 27, "Tollbridge", garrison: 6000);
        c.Put(BuiltInMapObjects.Marketplace, 65, 25);
        c.Put(BuiltInMapObjects.MapTavern, 78, 25);
        c.Put(BuiltInMapObjects.Stables, 29, 17);
        c.Put(BuiltInMapObjects.Stables, 111, 17);
        c.Put(BuiltInMapObjects.ArtifactMerchant, 73, 8);

        c.River(RiverType.Clear, (73, 3), (71, 10), (72, 17));
        c.River(RiverType.Clear, (72, 25), (80, 28), (77, 38));

        c.Road(RoadType.Cobblestone, (17, 20), (31, 20), (43, 20), (58, 21), (66, 24), (72, 33), (79, 24), (87, 20), (100, 20), (112, 20), (126, 20));
        c.Road(RoadType.Dirt, (43, 20), (50, 9), (68, 14), (79, 14), (92, 9), (100, 20));
        c.Road(RoadType.Dirt, (17, 20), (20, 7), (36, 6), (43, 20));
        c.Road(RoadType.Dirt, (17, 20), (4, 22), (10, 33), (26, 27), (31, 20));
        c.Road(RoadType.Dirt, (126, 20), (123, 7), (107, 6), (100, 20));
        c.Road(RoadType.Dirt, (126, 20), (139, 22), (133, 33), (118, 27), (112, 20));
        c.Road(RoadType.Dirt, (43, 20), (48, 32), (66, 35), (72, 33));
        c.Road(RoadType.Dirt, (100, 20), (96, 32), (78, 35), (72, 33));

        c.Scene(Scenes.DesertCamp, 25, 22, 6, 4, 7);
        c.Scene(Scenes.DesertRuins, 7, 30, 7, 5, 8);
        c.Scene(Scenes.OrcCamp, 50, 27, 6, 5, 6);
        c.Scene(Scenes.Behemoths, 55, 13, 5, 5, 4);
        c.Scene(Scenes.Village, 66, 20, 5, 4, 7);
        c.Scene(Scenes.Village, 95, 26, 6, 4, 7);
        c.Rows(Scenes.Fields, 104, 26, 2, 3, 3, 2);
        c.Rows(Scenes.Orchard, 90, 13, 3, 2, 2, 2);
        c.Scene(Scenes.Farm, 87, 25, 6, 3, 6);
        c.Scene(Scenes.TundraCamp, 116, 25, 6, 4, 6);
        c.Scene(Scenes.WinterVillage, 129, 27, 6, 5, 7);
        c.Scene(Scenes.MammothFall, 138, 30, 5, 5, 4);

        c.Sign(24, 21, "Halfway Wells, 30 miles. Tollbridge, 60. The snowline, 120. Water at none of the places marked on your map.");
        c.Sign(118, 21, "Millbrook, 30 miles. Tollbridge, 60. The dunes, 120. Bring a hat. You will want it at one end or the other.");
        c.Quest("the last caravan", 68, 9, QuestForms.Resources(Composer.Goods((ResourceType.Gold, 2000)),
                "I sold my last camel to the west and my last sledge to the east. Lend me two thousand, and you can have what I was carrying.",
                Composer.Gives("equestrians-gloves"), Composer.Gives(ResourceType.Mercury, 6), Composer.Gives(ResourceType.Crystal, 6)),
            "Two thousand, friend. The road is long and I have only one shoe.", "You will not regret it. Well, you may. But not today.");

        c.Cropland(
            (90, 13, "pear"), (92, 13, "russet"), (94, 15, "pear"), (104, 26, "lodged"),
            (107, 28, "swath"), (104, 30, "gleaned"), (60, 15, "fallow"));

        c.Players(4, teams: [0, 0, 1, 1]);
        c.Story(
            "Everything that is worth stealing has gone along the Long Road: salt and silk one way, furs and iron the other.",
            "The toll at Tollbridge has not been paid since spring. In the west and in the east they are arguing about who should collect it.");
        c.ExactSite(BuiltInMapObjects.TownGate, 78, 12);

        c.ShrineSchools(3, TownIds.Academy);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 77, 5);

        c.Rumours(
            "In the Upper Pastures there is a gate that opens onto your own town square, wherever that may be.",
            "Camels will not go east of the Sheepwalk. Sledge dogs will not go west of it.",
            "The merchant in the Upper Pastures buys anything, and does not ask whose it was.",
            "Tollbridge has a garrison, but its captain can be reasoned with. Bring more reasons than he has.");
        return c;
    }
}
