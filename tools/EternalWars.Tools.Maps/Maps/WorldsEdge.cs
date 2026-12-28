using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>A continent with every kind of ground on it, eight realms round a mountain of fire, and a second world of caverns below.</summary>
internal static partial class Atlas
{
    public static Composer WorldsEdge()
    {
        var c = new Composer("World's Edge",
            "Eight realms on the last continent, from the ice in the north to the dunes in the south. Beyond the coast there is nothing at all. Below it, there is rather a lot.",
            144, 144, Water, levels: 2) { FixedPlots = true };

        // The continent, and its climates round the compass.
        c.Blob(Grass, 72, 72, 58, 58, 0.4);
        foreach (var (x, y) in new[] { (72, 18), (119, 25), (126, 72), (119, 120), (72, 127), (26, 120), (18, 72), (26, 25) })
        {
            c.Blob(Grass, x, y, 25, 22, 0.55);
        }

        // Bays bitten out between the realms, and a few islands nobody lives on.
        c.Blob(Water, 47, 4, 5, 10, 0.7);
        c.Blob(Water, 98, 3, 5, 9, 0.7);
        c.Blob(Water, 141, 47, 10, 5, 0.7);
        c.Blob(Water, 141, 98, 9, 5, 0.7);
        c.Blob(Water, 99, 141, 5, 9, 0.7);
        c.Blob(Water, 47, 141, 5, 10, 0.7);
        c.Blob(Water, 3, 98, 9, 5, 0.7);
        c.Blob(Water, 3, 47, 9, 5, 0.7);

        c.Blob(Snow, 72, 14, 30, 24, 0.4, [Grass]);
        c.Blob(Tundra, 122, 24, 28, 27, 0.4, [Grass]);
        c.Blob(Rough, 126, 72, 25, 25, 0.4, [Grass]);
        c.Blob(Sand, 122, 121, 29, 27, 0.4, [Grass]);
        c.Blob(Highlands, 22, 24, 27, 27, 0.4, [Grass]);
        c.Blob(ForestFloor, 17, 72, 25, 25, 0.4, [Grass]);
        c.Blob(Swamp, 21, 121, 27, 27, 0.4, [Grass]);
        c.Patches(Dirt, 0.1, 9, [Grass, Rough]);
        c.Patches(Grass, 0.36, 10, [Swamp]);
        c.Patches(Wasteland, 0.16, 11, [Sand, Rough]);
        c.Patches(Tundra, 0.14, 10, [Snow]);

        // The middle: cursed ground on the west side, wasteland on the east, and the mountain between.
        c.Blob(CursedLands, 53, 73, 14, 15, 0.45);
        c.Blob(Wasteland, 91, 71, 14, 15, 0.45);
        c.Blob(StoneCircles, 72, 97, 13, 9, 0.5);
        c.Blob(Ice, 72, 45, 13, 8, 0.5);
        c.Blob(Lava, 72, 72, 15, 13, 0.4);
        c.Rim(Beach, Water, 2.4, [Grass, ForestFloor, Sand, Highlands, Dirt], 0.8);

        // Ranges between the realms, short enough to walk round.
        c.Band(Rock, 5, [(48, 4), (47, 17), (51, 28)], 0.8);
        c.Band(Rock, 5, [(96, 4), (97, 17), (93, 28)], 0.8);
        c.Band(Rock, 5, [(140, 48), (127, 47), (116, 51)], 0.8);
        c.Band(Rock, 5, [(140, 96), (127, 97), (116, 93)], 0.8);
        c.Band(Rock, 5, [(96, 140), (97, 127), (93, 116)], 0.8);
        c.Band(Rock, 5, [(48, 140), (47, 127), (51, 116)], 0.8);
        c.Band(Rock, 5, [(4, 96), (17, 97), (28, 93)], 0.8);
        c.Band(Rock, 5, [(4, 48), (17, 47), (28, 51)], 0.8);
        c.Blob(Rock, 72, 71, 5, 4, 0.6);
        c.Blob(Water, 47, 45, 6, 5, 0.6);
        c.Blob(Water, 97, 99, 6, 5, 0.6);
        c.Blob(Water, 98, 45, 5, 6, 0.6);
        c.Blob(Water, 46, 99, 5, 6, 0.6);
        c.Tidy();

        // Below: a round hall under the mountain, four realms of caves, and passages from each to the next.
        c.Level = 1;
        c.Fill(Rock);
        c.Blob(Subterranean, 72, 72, 22, 20, 0.5);
        foreach (var (x, y) in new[] { (36, 36), (108, 36), (108, 108), (36, 108) })
        {
            c.Blob(Subterranean, x, y, 26, 23, 0.6);
            c.Blob(Rock, x + ((72 - x) / 6), y - ((72 - y) / 5), 5, 4, 0.8);
            c.Band(Subterranean, 6, [(x, y), ((x + 72) / 2, (y + 72) / 2), (72, 72)], 0.4);
        }

        foreach (var (x, y) in new[] { (72, 32), (112, 72), (72, 112), (32, 72) })
        {
            c.Blob(Subterranean, x, y, 11, 9, 0.7);
        }

        c.Band(Subterranean, 6, [(40, 40), (56, 31), (72, 36), (88, 31), (104, 40)], 0.5);
        c.Band(Subterranean, 6, [(104, 40), (113, 56), (108, 72), (113, 88), (104, 104)], 0.5);
        c.Band(Subterranean, 6, [(104, 104), (88, 113), (72, 108), (56, 113), (40, 104)], 0.5);
        c.Band(Subterranean, 6, [(40, 104), (31, 88), (36, 72), (31, 56), (40, 40)], 0.5);
        c.Patches(RockyGround, 0.12, 8, [Subterranean]);
        c.Blob(Ice, 37, 33, 15, 12, 0.6, [Subterranean, RockyGround]);
        c.Blob(Lava, 107, 111, 15, 12, 0.6, [Subterranean, RockyGround]);
        c.Blob(CoalMine, 107, 33, 15, 12, 0.6, [Subterranean, RockyGround]);
        c.Blob(Water, 38, 116, 8, 4, 0.6);
        c.Blob(Water, 26, 98, 4, 6, 0.6);
        c.Blob(Lava, 72, 70, 8, 5, 0.6);
        c.Blob(Water, 62, 80, 4, 3, 0.6);
        c.Tidy();
        c.Level = 0;

        ResourceType[] one = [ResourceType.Mercury];
        c.Start(0, "Whitehorn", 69, 10, Kits.Snowfield, null, one, mood: AtmospherePreset.CrystalDaylight);
        c.Start(1, "Windrest", 114, 18, Kits.TundraLand, null, one, mood: AtmospherePreset.AutumnChill);
        c.Start(2, "Redgrass", 121, 65, Kits.Steppe, null, one, mood: AtmospherePreset.CopperSunset);
        c.Start(3, "Saffron Gate", 114, 113, Kits.Desert, null, one, mood: AtmospherePreset.ScorchingSun);
        c.Start(4, "Longacre", 69, 120, Kits.Farmland, null, one, mood: AtmospherePreset.Morning);
        c.Start(5, "Stiltwater", 24, 113, Kits.Marsh, null, one, mood: AtmospherePreset.MistyMarsh);
        c.Start(6, "Greenmantle", 17, 65, Kits.Woodland, null, one, mood: AtmospherePreset.SunlitCanopy);
        c.Start(7, "Cragholm", 24, 18, Kits.Highland, null, one, mood: AtmospherePreset.Overcast);

        ResourceType[] far = [ResourceType.Gold, ResourceType.Crystal, ResourceType.Sulfur];
        c.Region("the Mountain of Fire", 72, 72, Kits.LavaLand, 4, [ResourceType.Gold, ResourceType.Gold], 0.5, 6, size: 0.9, mood: AtmospherePreset.VolcanicTwilight);
        c.Region("the Hollow Barony", 52, 73, Kits.Cursed, 3, far, 0.6, mood: AtmospherePreset.GothicGloom);
        c.Region("the Bone Flats", 92, 71, Kits.Bonefield, 3, far, 0.55, mood: AtmospherePreset.Ashfall);
        c.Region("the Blue Floes", 72, 45, Kits.Glacier, 3, far, 0.58, mood: AtmospherePreset.NorthernLights);
        c.Region("the Stone Parliament", 72, 97, Kits.StoneRings, 3, far, 0.58, mood: AtmospherePreset.SpectralMist);
        c.Region("the Northwest March", 47, 40, Kits.Highland, 2, far, 0.62);
        c.Region("the Northeast March", 98, 40, Kits.TundraLand, 2, far, 0.62);
        c.Region("the Southeast March", 98, 103, Kits.Steppe, 2, far, 0.62);
        c.Region("the Southwest March", 46, 103, Kits.Woodland, 2, far, 0.62);
        c.Level = 1;
        c.Region("the Furnace Hall", 72, 72, Kits.LavaLand, 4, [ResourceType.Gold, ResourceType.Gold], 0.5, 6, mood: AtmospherePreset.SmolderingDepths);
        c.Region("the Frozen Vaults", 40, 40, Kits.Glacier, 3, far, 0.55, 5.5, mood: AtmospherePreset.ColdCavern);
        c.Region("the Old Diggings", 104, 40, Kits.Coalfield, 3, far, 0.55, 5.5, mood: AtmospherePreset.IndustrialHaze);
        c.Region("the Ember Galleries", 104, 104, Kits.LavaLand, 3, far, 0.55, 5.5, mood: AtmospherePreset.SmolderingDepths);
        c.Region("the Glowing Gardens", 40, 104, Kits.Cavern, 3, far, 0.55, 5.5, mood: AtmospherePreset.Bioluminescence);

        c.Town("dungeon", 69, 78, "Underking's Seat", garrison: 14000);
        c.Site("artifact.relic", 78, 78, 16000, ["dungeon.shadow-horror", "inferno.pit-fiend"]);
        c.Level = 0;
        c.Town("inferno", 69, 63, "Pyre", garrison: 14000);
        c.Town("necropolis", 49, 69, "Vigil", garrison: 8000);
        c.Town(null, 90, 67, "Lastmarrow", garrison: 8000);
        c.Town("academy", 69, 41, "Prism", garrison: 8000);
        c.Town("sylvan", 69, 94, "Speaker's Rest", garrison: 8000);
        c.Site("artifact.relic", 76, 76, 16000, ["inferno.devil", "dragon-utopia.red-dragon"]);

        c.Link(BuiltInMapObjects.SubterraneanGate, (41, 37, 0), (41, 45, 1));
        c.Link(BuiltInMapObjects.SubterraneanGate, (103, 37, 0), (103, 45, 1));
        c.Link(BuiltInMapObjects.SubterraneanGate, (103, 106, 0), (103, 98, 1));
        c.Link(BuiltInMapObjects.SubterraneanGate, (41, 106, 0), (41, 98, 1));

        c.River(RiverType.Icy, (72, 38), (62, 34), (58, 22), (57, 3));
        c.River(RiverType.Clear, (50, 48), (40, 55), (20, 56), (3, 58));
        c.River(RiverType.Clear, (42, 102), (32, 108), (30, 120), (36, 140));
        c.River(RiverType.Clear, (101, 42), (112, 38), (126, 40), (140, 37));
        c.River(RiverType.Clear, (100, 102), (110, 106), (112, 126), (108, 140));
        c.River(RiverType.Lava, (76, 68), (84, 60), (80, 53));
        c.River(RiverType.Lava, (68, 76), (60, 84), (63, 90));

        // The coast road, the spokes to the mountain and the ring road round it.
        c.Road(RoadType.Gravel, (72, 16), (97, 32), (117, 24), (113, 45), (124, 71), (112, 98), (117, 119), (97, 112), (72, 126), (47, 112), (27, 119), (32, 98), (20, 71), (31, 45), (27, 24), (47, 32), (72, 16));
        c.Road(RoadType.Gravel, (72, 16), (72, 46), (72, 68));
        c.Road(RoadType.Gravel, (124, 71), (92, 72), (75, 69));
        c.Road(RoadType.Gravel, (72, 126), (72, 99), (72, 78));
        c.Road(RoadType.Gravel, (20, 71), (52, 74), (68, 69));
        c.Road(RoadType.Dirt, (72, 46), (90, 50), (92, 72), (89, 94), (72, 99), (55, 94), (52, 74), (54, 50), (72, 46));
        c.Road(RoadType.Dirt, (43, 40), (54, 50));
        c.Road(RoadType.Dirt, (104, 40), (90, 50));
        c.Road(RoadType.Dirt, (104, 109), (89, 94));
        c.Road(RoadType.Dirt, (42, 109), (55, 94));
        c.Level = 1;
        foreach (var (x, y) in new[] { (42, 48), (104, 48), (104, 101), (42, 101) })
        {
            c.Road(RoadType.Dirt, (x, y), ((x + 72) / 2, (y + 74) / 2), (72, 84));
        }

        c.Road(RoadType.Dirt, (42, 48), (56, 31), (72, 36), (88, 31), (104, 48), (113, 58), (108, 72), (113, 86), (104, 101), (88, 113), (72, 108), (56, 113), (42, 101), (31, 86), (36, 72), (31, 58), (42, 48));

        c.Scene(Scenes.DungeonOutpost, 72, 82, 9, 5, 5);
        c.Scene(Scenes.DelveWorks, 104, 36, 9, 7, 8);
        c.Scene(Scenes.Dungeonside, 40, 106, 10, 9, 9);
        c.Landmark("mound.art-landmark-mycelium-throne", 37, 100, 9);
        c.Landmark("ruins.art-landmark-violet-parasols", 46, 101, 9);
        c.Landmark("rock.art-landmark-geode-cluster", 34, 46, 9);
        c.Landmark("ruins.art-landmark-frost-gate", 43, 34, 9);
        c.Landmark("ruins.art-landmark-black-organ", 101, 110, 9);
        c.Landmark("rock.art-landmark-glass-jaws", 73, 68, 9);
        c.Level = 0;

        c.Redress((36, 40, "mountain.authored-talus"));
        c.Scene(Scenes.WinterVillage, 81, 17, 7, 5, 8);
        c.Scene(Scenes.TundraCamp, 126, 28, 6, 6, 8);
        c.Scene(Scenes.MammothFall, 108, 14, 5, 4, 3);
        c.Scene(Scenes.OrcCamp, 129, 77, 6, 6, 7);
        c.Scene(Scenes.DesertCamp, 126, 118, 6, 6, 8);
        c.Scene(Scenes.DesertRuins, 108, 125, 6, 6, 8);
        c.Scene(Scenes.Village, 81, 127, 7, 5, 8);
        c.Rows(Scenes.Fields, 60, 130, 2, 3, 3, 2);
        c.Rows(Scenes.Orchard, 61, 119, 3, 2, 2, 2);
        c.Scene(Scenes.FishingVillage, 18, 122, 6, 6, 8);
        c.Scene(Scenes.SylvanGrove, 14, 78, 6, 6, 7);
        c.Scene(Scenes.Woodcutters, 28, 66, 5, 5, 7);
        c.Scene(Scenes.MineWorks, 18, 25, 6, 6, 5);
        c.Scene(Scenes.InfernoWorks, 72, 74, 11, 9, 9);
        c.Landmark("mountain.authored-caldera", 72, 60, 8);
        c.Landmark("ruins.art-landmark-broken-caldera", 64, 71, 8);
        c.Landmark("rock.art-landmark-furnace-crown", 80, 73, 8);
        c.Scene(Scenes.Mausoleum, 51, 77, 9, 7, 8);
        c.Rows(Scenes.Graves, 45, 64, 3, 3, 2, 2);
        c.Scene(Scenes.DragonBones, 93, 76, 9, 8, 8);
        c.Scene(Scenes.AcademyOutpost, 75, 46, 9, 5, 5);
        c.Landmark("ruins.art-landmark-polar-crown", 64, 45, 8);
        c.Landmark("rock.art-landmark-calving-cathedral", 80, 45, 8);
        c.Scene(Scenes.StoneCouncil, 73, 99, 10, 6, 8);
        c.Scene(Scenes.Wrecks, 4, 60, 4, 10, 5);
        c.Scene(Scenes.Wrecks, 139, 84, 4, 10, 5);

        c.Sign(74, 30, "South: Prism. Further south: Pyre. If your boots begin to smoke, you have gone far enough.");
        c.Sign(35, 73, "East: Vigil. The inn is open. It has always been open.");
        c.Sign(110, 72, "West: the Bone Flats. Do not feed the bones.");
        c.Sign(73, 109, "North: the Stone Parliament. Now in session. It has been in session for two thousand years.");
        c.Quest("the last map-maker", 49, 33, QuestForms.Resources(Composer.Goods((ResourceType.Gold, 2500)),
                "I have walked the whole coast to find out what lies beyond it. I have a great deal of paper, and no money left to draw on it.",
                Composer.Gives("spyglass"), Composer.Teaches(3000)),
            "Two and a half thousand, and you shall see your name on a cape.", "Thank you. Now I can write it down: nothing. Nothing at all, in every direction.");
        c.Quest("the speaker's staff", 58, 99, QuestForms.Creatures([new CreatureStack(new CreatureId("academy.dwarf"), 20)],
                "The Parliament of Stones has a motion before it, and nobody to carry it. Twenty dwarves could.",
                Composer.Gives("orb-of-silt"), Composer.Gives(ResourceType.Gold, 3000)),
            "Twenty dwarves, with ropes. The motion weighs nine tons.", "Carried. The next vote is in four hundred years.");

        c.Cropland(
            (63, 119, "pear"), (65, 119, "russet"), (61, 121, "split"), (65, 121, "pear"),
            (63, 130, "lodged"), (63, 132, "swath"), (60, 134, "gleaned"), (57, 94, "fallow"));

        c.Players(8);
        c.Story(
            "There were other continents once. The old charts show them, with their cities and their kings. The ships that went to look for them found the edge.",
            "This one is all that is left. Eight realms share it, and in the middle of it the Mountain of Fire has begun to wake.");
        c.News(8, "A shepherd from the Northwest March says he fell down a hole and walked home underground. He was gone for a week. He is wearing a very good coat.");
        c.Border(ObjectColour.Black, (56, 83), (59, 69));
        c.ExactSite(BuiltInMapObjects.AbandonedMineId(ResourceType.Crystal), 96, 41, level: 1);

        c.ShrineSchools(1,
            TownIds.Academy, TownIds.Sylvan, TownIds.Inferno, TownIds.Inferno, TownIds.Haven, TownIds.Necropolis,
            TownIds.Sylvan, TownIds.Haven, TownIds.Dungeon, TownIds.Dungeon, TownIds.Inferno, TownIds.Inferno,
            TownIds.Dungeon);
        c.ShrineSchools(2,
            TownIds.Academy, TownIds.Sylvan, TownIds.Inferno, TownIds.Academy, TownIds.Haven, TownIds.Necropolis,
            TownIds.Sylvan, TownIds.Haven, TownIds.Academy, TownIds.Dungeon, TownIds.Academy, TownIds.Necropolis,
            TownIds.Academy, TownIds.Necropolis, TownIds.Inferno, TownIds.Dungeon);
        c.ShrineSchools(3, TownIds.Academy, TownIds.Inferno, TownIds.Necropolis, TownIds.Haven, TownIds.Sylvan, TownIds.Dungeon);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 79, 67);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(2), 84, 83);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(3), 67, 67, level: 1);

        c.Rumours(
            "The black key is kept southwest of the Mountain of Fire. In the Old Diggings below, the crystal miners have gone silent.",
            "Four old gates lead down, one in every march. Nobody remembers digging them.",
            "If you sail far enough you can hear the sea falling.",
            "Pyre pays for coal, sulfur and bad news.",
            "The Underking has not been seen for a century. His orders arrive every morning.");
        return c;
    }
}
