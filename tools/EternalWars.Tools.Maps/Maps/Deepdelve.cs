using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Two mining towns on black ground, and the caves they have dug into: the richer half of the map lies below.</summary>
internal static partial class Atlas
{
    public static Composer Deepdelve()
    {
        var c = new Composer("Deepdelve",
            "Two mining companies share one mountain. Their tunnels have met something that was there first.", 64, 64, CoalMine, levels: 2) { FixedPlots = true };

        // Above: slag and coal between green hills that nobody has dug up yet.
        c.Patches(Dirt, 0.18, 9, [CoalMine]);
        c.Patches(RockyGround, 0.14, 8, [CoalMine]);
        c.Blob(Highlands, 10, 10, 12, 10, 0.5);
        c.Blob(Highlands, 54, 54, 12, 10, 0.5);
        c.Band(Rock, 6, [(18, 26), (32, 32), (46, 38)], 0.7);
        c.Blob(Rock, 60, 30, 5, 4, 0.7);
        c.Blob(Rock, 4, 34, 5, 4, 0.7);
        c.Blob(Water, 24, 44, 4, 3, 0.6);
        c.Blob(Water, 41, 19, 4, 3, 0.6);
        c.Tidy();
        c.Band(CoalMine, 4.4, [(28, 36), (36, 28)], 0.1, [Rock]);

        // Below: halls and passages cut out of the rock, a black lake in the middle.
        c.Level = 1;
        c.Fill(Rock);
        c.Blob(Subterranean, 32, 32, 14, 11, 0.5);
        c.Blob(Subterranean, 10, 14, 9, 11, 0.5);
        c.Blob(Subterranean, 54, 50, 9, 11, 0.5);
        c.Blob(Subterranean, 50, 12, 12, 8, 0.5);
        c.Blob(Subterranean, 14, 52, 12, 8, 0.5);
        c.Band(Subterranean, 4.6, [(10, 14), (22, 22), (32, 32), (44, 42), (54, 50)], 0.3);
        c.Band(Subterranean, 4.6, [(10, 14), (30, 9), (50, 12), (56, 30), (54, 50)], 0.4);
        c.Band(Subterranean, 4.6, [(10, 14), (7, 34), (14, 52), (34, 56), (54, 50)], 0.4);
        c.Patches(RockyGround, 0.12, 7, [Subterranean]);
        c.Blob(Lava, 50, 12, 6, 4, 0.6, [Subterranean, RockyGround]);
        c.Blob(Water, 32, 30, 5, 3, 0.6);
        c.Blob(Water, 12, 53, 3.4, 2.4, 0.6);
        c.Tidy();
        c.Level = 0;

        c.Start(0, "Pickaxe Hill", 48, 4, Kits.Coalfield, null, [ResourceType.Mercury], mood: AtmospherePreset.IndustrialHaze);
        c.Start(1, "Lantern Row", 9, 50, Kits.Coalfield, null, [ResourceType.Mercury], mood: AtmospherePreset.IndustrialHaze);
        c.Region("the Green Side", 12, 12, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Sulfur], 0.62);
        c.Region("the Far Green", 53, 51, Kits.Highland, 2, [ResourceType.Gold, ResourceType.Sulfur], 0.62);
        c.Region("the Slag Gap", 32, 32, Kits.Coalfield, 2, [ResourceType.Crystal], 0.55, mood: AtmospherePreset.BlackDust);
        c.Level = 1;
        c.Region("the Black Lake", 32, 36, Kits.Cavern, 4, [ResourceType.Gold, ResourceType.Gold], 0.5, 6, mood: AtmospherePreset.DeepDarkness);
        c.Region("the Mushroom Halls", 10, 15, Kits.Cavern, 2, [ResourceType.Crystal, ResourceType.Mercury], 0.6, mood: AtmospherePreset.Bioluminescence);
        c.Region("the Echo Halls", 54, 49, Kits.Cavern, 2, [ResourceType.Crystal, ResourceType.Mercury], 0.6, mood: AtmospherePreset.Bioluminescence);
        c.Region("the Hot Shafts", 50, 13, Kits.LavaLand, 3, [ResourceType.Gold, ResourceType.Sulfur], 0.55, mood: AtmospherePreset.SmolderingDepths);
        c.Region("the Wet Workings", 14, 50, Kits.Cavern, 3, [ResourceType.Gold, ResourceType.Sulfur], 0.55, mood: AtmospherePreset.ColdCavern);

        c.Town("dungeon", 29, 38, "Undermere", garrison: 9000);
        c.Put(BuiltInMapObjects.UndergroundCartographer, 38, 30);
        c.Site("artifact.relic", 25, 29, 14000);
        c.Level = 0;
        c.Link(BuiltInMapObjects.SubterraneanGate, (42, 13, 0), (47, 7, 1));
        c.Link(BuiltInMapObjects.SubterraneanGate, (20, 47, 0), (17, 49, 1));
        c.Link(BuiltInMapObjects.SubterraneanGate, (14, 17, 0), (12, 17, 1));
        c.Link(BuiltInMapObjects.SubterraneanGate, (49, 45, 0), (51, 46, 1));

        c.Road(RoadType.Gravel, (51, 10), (44, 15), (32, 32), (20, 48), (12, 56));
        c.Road(RoadType.Gravel, (51, 10), (30, 9), (13, 14), (7, 27), (9, 42), (12, 56));
        c.Road(RoadType.Gravel, (51, 10), (55, 24), (56, 40), (51, 48), (32, 55), (12, 56));
        c.Road(RoadType.Dirt, (32, 32), (24, 15), (14, 18));
        c.Road(RoadType.Dirt, (32, 32), (42, 48), (50, 47));
        c.Level = 1;
        c.Road(RoadType.Dirt, (48, 8), (50, 13), (32, 11), (13, 18), (22, 23), (32, 44), (44, 42), (52, 47));
        c.Road(RoadType.Dirt, (18, 50), (32, 44));
        c.Road(RoadType.Dirt, (18, 50), (8, 36), (13, 18));
        c.Road(RoadType.Dirt, (50, 13), (57, 30), (52, 47));

        c.Scene(Scenes.DungeonOutpost, 26, 40, 7, 5, 5);
        c.Scene(Scenes.DelveWorks, 44, 10, 7, 5, 7);
        c.Scene(Scenes.DelveWorks, 21, 52, 7, 5, 7);
        c.Scene(Scenes.Dungeonside, 10, 11, 8, 8, 9);
        c.Scene(Scenes.Dungeonside, 55, 53, 8, 8, 9);
        c.Landmark("mound.art-landmark-mycelium-throne", 9, 9, 12);
        c.Landmark("ruins.art-landmark-violet-parasols", 56, 54, 12);
        c.Level = 0;
        c.Scene(Scenes.MineWorks, 43, 9, 7, 5, 9);
        c.Scene(Scenes.MineWorks, 21, 54, 7, 5, 9);
        c.Scene(Scenes.MineWorks, 33, 28, 9, 5, 6);
        c.Scene(Scenes.MineWorks, 57, 18, 5, 6, 6);
        c.Scene(Scenes.MineWorks, 6, 44, 5, 5, 6);
        c.Scene(Scenes.Farm, 15, 9, 7, 5, 6);
        c.Scene(Scenes.Farm, 53, 57, 7, 4, 6);

        // Decaying pit props and shelf fungi in the galleries below Shaft Two.
        c.Level = 1;
        c.Redress(
            (19, 52, "thicket.authored-wild-fungi-tail"),
            (23, 54, "thicket.authored-wild-fungi-antlers"),
            (25, 52, "thicket.authored-wild-fungi-sulphur"),
            (26, 48, "thicket.authored-wild-fungi-inkcaps"),
            (21, 54, "thicket.authored-wild-fungi-trumpets"));
        c.Level = 0;
        // The collapsed heading at Shaft Two, with its spoil, air shaft and stranded tub.
        c.Redress(
            (20, 56, "ruins.authored-regional-coal-tower"),
            (18, 53, "outcrop.authored-regional-coal-spoil"),
            (18, 58, "ruins.authored-regional-coal-gallery"),
            (21, 53, "relic.authored-regional-coal-tub"));

        c.Sign(39, 14, "Shaft One. Lamps out means run.");
        c.Sign(22, 51, "Shaft Two. The company is not responsible for what comes up.");
        c.Quest("the canary", 34, 24, QuestForms.Resources(Composer.Goods((ResourceType.Lumber, 8), (ResourceType.Ore, 8)),
                "Forty of us went down, and the props gave way behind us. I came out for timber and iron. They are still knocking.",
                Composer.Gives(ResourceType.Gold, 2500), Composer.Sends("academy.dwarf", 30)),
            "Eight of timber, eight of iron. Quick, before the knocking stops.", "Bless you. Come down with me and see their faces.");

        c.Players(2);
        c.Story(
            "Pickaxe Hill and Lantern Row have dug towards each other for thirty years, each hoping to reach the mother lode first.",
            "Last week both shafts broke through into the same hall. There were already torches on the walls.");
        c.ExactSite(DepositRules.Id(ResourceType.Ore), 25, 31, level: 1);
        c.ExactSite(BuiltInMapObjects.AbandonedMineId(ResourceType.Sulfur), 49, 14, level: 1);

        c.ShrineSchools(1, TownIds.Dungeon, TownIds.Dungeon, TownIds.Dungeon);
        c.ShrineSchools(2, TownIds.Academy, TownIds.Academy, TownIds.Inferno, TownIds.Necropolis);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 11, 17);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(2), 52, 49, level: 1);

        c.Rumours(
            "The Hot Shafts closed when the miners heard digging from below. There is fresh ore west of the Black Lake.",
            "There is a town at the bottom of the mountain. It sends its tax collectors up at night.",
            "The mushrooms in the west halls glow brighter when you talk. Nobody likes to think why.",
            "Follow the old rails. They were here before the company.");
        return c;
    }
}
