using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Tools.Maps;

/// <summary>A tidal marsh cut by channels: one old causeway across it, a drowned abbey in the middle, wreckers on the shore.</summary>
internal static partial class Atlas
{
    public static Composer SaltfenCauseway()
    {
        var c = new Composer("Saltfen Causeway",
            "One old road crosses the salt marsh, and the tide takes whatever leaves it. The dead hold the west end, the reed folk the east.", 72, 48, Swamp) { FixedPlots = true };

        c.Blob(CursedLands, 6, 12, 15, 13, 0.5);
        c.Patches(ForestFloor, 0.10, 8, [Swamp], (52, 20, 20, 22));
        c.Patches(Grass, 0.10, 6, [Swamp], (60, 32, 14, 14));

        // The sea along the south, channels running up from it, meres in the marsh.
        c.Band(Water, 7, [(-4, 47), (20, 46), (44, 49), (76, 45)], 0.7);
        c.Band(Water, 3.2, [(24, 48), (25, 36), (19, 25), (25, 12), (22, -2)], 0.6);
        c.Band(Water, 3.2, [(47, 48), (45, 37), (51, 26), (46, 13), (50, -2)], 0.6);
        c.Blob(Water, 36, 8, 7, 3.4, 0.6);
        c.Blob(Water, 33, 33, 4.5, 3, 0.6);
        c.Blob(Water, 64, 13, 4, 3, 0.6);
        c.Blob(Water, 9, 30, 4, 2.6, 0.6);
        c.Rim(Beach, Water, 2.4, [Swamp, CursedLands], 0.8);
        c.Patches(ShallowWater, 0.4, 5, [Beach]);
        c.Patches(ShallowWater, 0.07, 5, [Swamp]);
        c.Tidy();

        // The fords where a rider can cross at low tide.
        c.Blob(ShallowWater, 25, 37, 3, 2.4);
        c.Blob(ShallowWater, 46, 14, 3, 2.4);

        c.Start(0, "Grimsedge", 4, 9, Kits.Cursed, "necropolis", [ResourceType.Mercury], mood: AtmospherePreset.SpectralMist);
        c.Start(1, "Reedhome", 60, 27, Kits.Marsh, "swamp-bestiary", [ResourceType.Mercury], mood: AtmospherePreset.MistyMarsh);
        c.Region("the Drowned Abbey", 36, 21, Kits.OldKingdom, 3, [ResourceType.Gold, ResourceType.Crystal], 0.62, 6, mood: AtmospherePreset.WillOWisps);
        c.Region("the Peat Banks", 35, 3, Kits.Marsh, 2, [ResourceType.Sulfur], 0.62);
        c.Region("Wreckers' Strand", 35, 40, Kits.Coast, 2, [ResourceType.Crystal], 0.55, 6);
        c.Region("the Gallows Flats", 12, 37, Kits.Cursed, 1, [ResourceType.Sulfur], 0.6, mood: AtmospherePreset.SpectralMist);
        c.Region("Heron Meres", 61, 8, Kits.Marsh, 1, [ResourceType.Crystal], 0.6, mood: AtmospherePreset.MistyMarsh);

        c.Town(null, 32, 16, "Saint Orrin's Abbey", garrison: 5000);
        c.Put(BuiltInMapObjects.WitchHut, 34, 4);
        c.Put(BuiltInMapObjects.NagaBank, 34, 38);
        c.Put(BuiltInMapObjects.Churchyard, 10, 41);
        c.Put(BuiltInMapObjects.Rainbow, 63, 17);

        c.Road(RoadType.Cobblestone, Dirt, (7, 15), (17, 21), (35, 22), (52, 27), (63, 33));
        c.Road(RoadType.Gravel, ShallowWater, (7, 15), (12, 37), (26, 37), (37, 40), (46, 36), (63, 33));
        c.Road(RoadType.Gravel, ShallowWater, (7, 15), (18, 5), (35, 3), (46, 13), (60, 8), (63, 33));

        c.Scene(Scenes.DrownedCity, 36, 27, 8, 4, 8);
        c.Redress((37, 24, "backwater.papyrus-bar"), (38, 25, "backwater.hollow-stools"));
        c.Scene(Scenes.FallenCity, 36, 14, 7, 3, 6);
        c.Scene(Scenes.FishingVillage, 57, 20, 6, 4, 7);
        c.Scene(Scenes.Wrecks, 38, 43, 12, 3, 8);
        c.Rows(Scenes.Graves, 13, 7, 4, 3, 2, 2);
        c.Scene(Scenes.Mausoleum, 14, 41, 6, 4, 6);
        c.Scene(Scenes.DeadVillage, 9, 25, 6, 4, 5);

        c.Sign(19, 19, "Keep to the stones. The marsh does not give back what it borrows.");
        c.Sign(54, 25, "Reedhome lets honest folk pass. The dead may turn round here.");
        c.Quest("the abbot's bell", 38, 8, QuestForms.Resources(Composer.Goods((ResourceType.Ore, 12)),
                "The abbey bell lies in the mud, and the abbot lies under it. Give me iron enough for a chain, and he will thank you himself.",
                Composer.Gives(ResourceType.Gold, 2000), Composer.Gives(ResourceType.Crystal, 6), Composer.Teaches(800)),
            "Twelve loads of ore for the chain. He is patient, but I am not.", "Good iron. Shall I ring for him?");

        c.Players(2);
        c.Factions(0, "necropolis");
        c.Factions(1, "swamp-bestiary");
        c.Story(
            "For nine hundred years the monks of Saint Orrin kept the causeway dry. Then the sea came in one night and kept the monks.",
            "Now lamps burn in the abbey again. Grimsedge and Reedhome both watch them, each from its own end of the road.");
        c.ExactSite(DepositRules.Id(ResourceType.Mercury), 28, 24);

        c.ShrineSchools(1, TownIds.Sylvan);
        c.ShrineSchools(2, TownIds.Necropolis);
        c.ExactSite(BuiltInMapObjects.WarcrySiteId(1), 39, 34);

        c.Rumours(
            "The beads in the mud west of the abbey are quicksilver. An alchemist could make a living there.",
            "Wreckers on the strand light false fires. What they gather, they bury.",
            "At low tide a horse can cross the channel in the south, if it is a brave horse.",
            "The abbey's lamps are lit every night, and nobody living buys the oil.");
        return c;
    }
}
