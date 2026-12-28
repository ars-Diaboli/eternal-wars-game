using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Two farm towns on a winding river, orchards, mills and a hill fort between them: the smallest and gentlest of the maps.</summary>
internal static partial class Atlas
{
    public static Composer HarvestVale()
    {
        var c = new Composer("Harvest Vale", "Two towns share one river, one mill road and one good harvest. Only one of them means to keep it.", 48, 48, Grass) { FixedPlots = true };

        // Wooded hills in the two free corners, ploughland along the river.
        c.Blob(Highlands, 7, 7, 14, 12);
        c.Blob(Highlands, 41, 41, 14, 12);
        c.Blob(ForestFloor, 3, 24, 7, 9);
        c.Blob(ForestFloor, 45, 24, 7, 9);
        c.Patches(Dirt, 0.16, 7, [Grass]);
        c.Blob(Water, 24, 24, 4.6, 3.2, 0.5);
        c.Blob(Rock, 2, 2, 6, 5, 0.6);
        c.Blob(Rock, 46, 46, 6, 5, 0.6);
        c.Rim(Dirt, Water, 1.2);
        c.Tidy();

        c.Start(0, "Applewick", 33, 3, Kits.Farmland, mines: [ResourceType.Crystal], mood: AtmospherePreset.GoldenHour);
        c.Start(1, "Barleyford", 8, 34, Kits.Farmland, mines: [ResourceType.Crystal], mood: AtmospherePreset.GoldenHour);
        c.Region("the Shepherds' Hills", 9, 11, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Sulfur], 0.62, 5.5);
        c.Region("the Beacon Hills", 40, 38, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Mercury], 0.62, 5.5);
        c.Region("Millwater", 24, 24, Kits.Farmland, 1, [ResourceType.Mercury, ResourceType.Sulfur], 0.45, 5.5, 0.9);

        c.River(RiverType.Clear, (5, 5), (12, 17), (21, 22));
        c.River(RiverType.Clear, (27, 25), (35, 31), (43, 42));
        c.Put(BuiltInMapObjects.WaterWheel, 15, 18);
        c.Put(BuiltInMapObjects.WaterWheel, 31, 29);
        c.Put(BuiltInMapObjects.MapTavern, 27, 19);

        c.Road(RoadType.Cobblestone, (36, 10), (31, 17), (20, 29), (11, 41));
        c.Road(RoadType.Gravel, (36, 10), (40, 24), (40, 36), (11, 41));
        c.Road(RoadType.Gravel, (11, 41), (8, 25), (9, 12), (36, 10));

        c.Scene(Scenes.Village, 30, 20, 5, 3.5, 7);
        c.Scene(Scenes.Village, 17, 28, 5, 3.5, 7);
        c.Rows(Scenes.Orchard, 41, 11, 3, 3, 2, 2);
        c.Rows(Scenes.Orchard, 2, 32, 3, 3, 2, 2);
        c.Rows(Scenes.Fields, 28, 12, 2, 2, 3, 2);
        c.Rows(Scenes.Fields, 16, 34, 2, 2, 3, 2);
        c.Rows(Scenes.Gardens, 43, 4, 1, 3, 2, 2);
        c.Rows(Scenes.Gardens, 3, 42, 1, 2, 2, 2);
        c.Scene(Scenes.Sheaves, 24, 33, 5, 3, 4);
        c.Scene(Scenes.Sheaves, 25, 14, 5, 3, 4);

        c.Sign(33, 12, "Applewick. Cider, apples, and a warm bed. Riders from Barleyford pay double.");
        c.Sign(14, 41, "Barleyford. The best beer on the river, whatever they say in Applewick.");
        c.Quest("the miller's flour", 22, 20, QuestForms.Resources(Composer.Goods((ResourceType.Lumber, 10)),
                "The great wheel is broken and the harvest waits. Bring me ten loads of timber, and I will share what is in the strongbox.",
                Composer.Gives(ResourceType.Gold, 2500), Composer.Teaches(500)),
            "Ten loads of timber, no less. The river does not wait.", "That is good oak. Will you leave it with me?");

        c.Cropland(
            (41, 11, "russet"), (45, 11, "pear"), (43, 13, "pear"), (41, 15, "russet"),
            (45, 13, "russet"), (4, 32, "split"), (6, 34, "russet"), (4, 36, "pear"),
            (6, 36, "russet"), (16, 34, "lodged"), (16, 36, "gleaned"), (19, 36, "swath"));

        c.Players(2);
        c.Story(
            "The last warm days of the year. In the vale between the Shepherds' Hills and the Beacon Hills the barns are full, and the two river towns no longer speak.",
            "Whoever holds the mill road at first frost will feed an army all winter.");
        c.ExactSite(DepositRules.Id(ResourceType.Lumber), 4, 24);

        c.ShrineSchools(1, TownIds.Sylvan);
        c.ShrineSchools(2, TownIds.Haven);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 10, 15);

        c.Rumours(
            "There is timber enough for another sawmill in the woods by the west road.",
            "The miller has not paid his wheelwright, they say, and the wheel has stopped.",
            "Shepherds saw a fire on the Beacon Hills, where nobody keeps a beacon any more.",
            "Old gold is still dug in the hills. The diggers do not like visitors.");
        return c;
    }
}
