using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>Haunted downland: a living town in the west, a dead one in the east, and the barrows of forgotten kings between them.</summary>
internal static partial class Atlas
{
    public static Composer Barrowlands()
    {
        var c = new Composer("Barrowlands",
            "The kings under the hills have slept for a thousand years. One side would like them to go on sleeping.", 64, 64, CursedLands) { FixedPlots = true };

        // The living country in the south-west fades into the cursed downs.
        c.Blob(Grass, 6, 54, 21, 19, 0.4);
        c.Patches(Dirt, 0.25, 7, [Grass]);
        c.Rim(Dirt, Grass, 2.6, [CursedLands], 0.9);
        c.Patches(Wasteland, 0.16, 9, [CursedLands]);
        c.Patches(Swamp, 0.07, 7, [CursedLands]);

        // The barrow ridge, broken in three places.
        c.Band(Rock, 4.4, [(8, 8), (17, 17), (23, 26)], 0.8);
        c.Band(Rock, 4.4, [(40, 40), (48, 47), (57, 55)], 0.8);
        c.Blob(Rock, 36, 60, 5, 3.4, 0.7);
        c.Blob(Rock, 27, 4, 5, 3.4, 0.7);
        c.Blob(Highlands, 32, 32, 10, 8, 0.5);
        c.Blob(Water, 14, 30, 4, 3, 0.6);
        c.Blob(Water, 49, 33, 4, 3, 0.6);
        c.Rim(Swamp, Water, 1.6, null, 0.8);
        c.Tidy();

        c.Start(0, "Candlebury", 6, 48, Kits.Farmland, "haven", [ResourceType.Crystal], mood: AtmospherePreset.Dusk);
        c.Start(1, "Mournhold", 51, 7, Kits.Cursed, "necropolis", [ResourceType.Crystal], mood: AtmospherePreset.GothicGloom);
        c.Region("the Kings' Barrows", 32, 33, Kits.StoneRings, 4, [ResourceType.Gold, ResourceType.Gold], 0.55, 6.5, mood: AtmospherePreset.SpectralMist);
        c.Region("the Weeping Downs", 10, 22, Kits.Cursed, 2, [ResourceType.Mercury, ResourceType.Sulfur], 0.62, mood: AtmospherePreset.SpectralMist);
        c.Region("the Drowned Lanes", 52, 40, Kits.Cursed, 2, [ResourceType.Mercury, ResourceType.Sulfur], 0.62, mood: AtmospherePreset.MistyMarsh);
        c.Region("Hangman's Heath", 32, 11, Kits.Wastes, 1, [ResourceType.Mercury], 0.6, mood: AtmospherePreset.ApproachingStorm);
        c.Region("Lychgate", 34, 52, Kits.Cursed, 1, [ResourceType.Sulfur], 0.6, mood: AtmospherePreset.GothicGloom);

        c.Town(null, 7, 15, "Weeping Down", garrison: 4000);
        c.Town(null, 50, 41, "Lanes End", garrison: 4000);
        c.Put(BuiltInMapObjects.Mansion, 31, 29);
        c.Put(BuiltInMapObjects.WarriorsTomb, 26, 34);
        c.Put(BuiltInMapObjects.WarriorsTomb, 37, 35);
        c.Put(BuiltInMapObjects.Crypt, 32, 37);
        c.Site("artifact.relic", 32, 26, 14000, ["necropolis.dark-knight", "necropolis.lich"]);

        c.Road(RoadType.Gravel, (9, 54), (21, 43), (32, 33), (43, 21), (54, 13));
        c.Road(RoadType.Dirt, (9, 54), (10, 36), (10, 22), (22, 13), (34, 11), (54, 13));
        c.Road(RoadType.Dirt, (9, 54), (24, 54), (34, 52), (45, 54), (53, 48), (54, 30), (54, 13));

        c.Scene(Scenes.Village, 16, 56, 7, 5, 7);
        c.Rows(Scenes.Orchard, 3, 41, 3, 2, 2, 2);
        c.Rows(Scenes.Fields, 16, 47, 2, 2, 3, 2);
        c.Rows(Scenes.Graves, 42, 8, 4, 4, 2, 2);
        c.Rows(Scenes.Graves, 28, 49, 4, 3, 2, 2);
        c.Rows(Scenes.Graves, 55, 24, 3, 4, 2, 2);
        c.Scene(Scenes.Mausoleum, 33, 45, 9, 4, 7);
        c.Scene(Scenes.Mausoleum, 45, 14, 6, 5, 6);
        c.Scene(Scenes.StoneCouncil, 32, 31, 9, 8, 7);
        c.Scene(Scenes.DeadVillage, 29, 13, 7, 5, 6);
        c.Scene(Scenes.DeadVillage, 45, 36, 5, 5, 5);
        c.Scene(Scenes.NecropolisOutpost, 57, 18, 5, 4, 5);

        // The remnants of a chapel among the graves.
        c.Redress((44, 8, "graveyard.toll-ruin"), (46, 12, "graveyard.rose-tracery"));
        // The last feast on Hangman's Heath.
        c.Redress(
            (32, 9, "ruins.authored-forsaken-hall"),
            (32, 6, "ruins.authored-forsaken-fountain"),
            (28, 8, "ruins.authored-forsaken-cage"),
            (29, 11, "deadwood.authored-forsaken-pears"),
            (25, 12, "blight.authored-forsaken-sunflowers"),
            (36, 17, "relic.authored-forsaken-paving"));
        // The funeral procession at Lychgate.
        c.Redress(
            (39, 50, "ruins.authored-forsaken-arch"),
            (39, 56, "ruins.authored-forsaken-steps"),
            (39, 44, "ruins.authored-forsaken-graves"),
            (40, 53, "relic.authored-forsaken-marker"),
            (38, 51, "blight.authored-forsaken-roses"),
            (44, 52, "relic.authored-forsaken-cloth"));
        // The lime burners and their tainted water.
        c.Redress(
            (61, 18, "ruins.authored-forsaken-kiln"),
            (60, 18, "outcrop.authored-forsaken-spring"),
            (57, 21, "outcrop.authored-forsaken-marl"),
            (62, 20, "relic.authored-forsaken-drain"));

        c.Sign(19, 43, "Candlebury ends here. Light your lamp, and do not answer if you are called by name.");
        c.Sign(45, 22, "Mournhold. Visitors are welcome to stay.");
        c.Quest("the gravedigger's pay", 24, 51, QuestForms.Resources(Composer.Goods((ResourceType.Gold, 1500)),
                "I have buried people here for forty years, and lately I have buried some of them twice. Pay me what I am owed, and I will tell you where the good ones lie.",
                Composer.Gives("skull-helmet"), Composer.Teaches(1500)),
            "Fifteen hundred. That is forty years of digging, and the overtime.", "Paid in full. Take this. He was not using it.");

        c.Cropland(
            (3, 41, "russet"), (5, 41, "split"), (7, 41, "pear"), (3, 43, "split"),
            (5, 43, "russet"), (19, 47, "fallow"), (16, 49, "lodged"), (19, 49, "gleaned"));

        c.Players(2);
        c.Factions(0, "haven", "sylvan", "academy", "stronghold");
        c.Factions(1, "necropolis", "inferno", "dungeon", "swamp-bestiary");
        c.Story(
            "Candlebury has kept a light in every window since the first king was laid under the hill. This autumn the lights began to go out, one after another.",
            "Across the downs, Mournhold has opened its gates. The barrows lie halfway between the two.");
        c.Lookout(ObjectColour.Black, (31, 35), (35, 18), (32, 56));

        c.ShrineSchools(1, TownIds.Necropolis, TownIds.Haven);
        c.ShrineSchools(2, TownIds.Haven);
        c.ShrineSchools(3, TownIds.Necropolis, TownIds.Dungeon);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 29, 34);

        c.Rumours(
            "From the heath or Lychgate, look through black glass. The same eye watches the barrows.",
            "The kings were buried with their guards. Nobody thought to tell the guards when to stop.",
            "On Hangman's Heath the ropes are new.",
            "If you hear singing at Lychgate, it is a funeral. If you know the tune, it is yours.");
        return c;
    }
}
