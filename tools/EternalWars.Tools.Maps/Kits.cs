using EternalWars.Core.Domain.Economy;
using static EternalWars.Core.Domain.Objects.BuiltInMapObjects;

namespace EternalWars.Tools.Maps;

/// <summary>The kinds of country the shipped maps are made of: beasts from the weakest to the strongest, sites, dwellings and what grows there.</summary>
internal static class Kits
{
    /// <summary>Sites that suit any country, drawn less often than a kit's own.</summary>
    public static string[] Everywhere { get; } =
        [LearningStone, MagicWell, MineralSpring, RallyFlag, TrainingGrounds, MarlettoTower, GardenOfRevelation, StarAxis, Observatory, ShrineId(1), ShrineId(2), TreeOfKnowledge, Obelisk];

    public static Kit Farmland { get; } = new(
        ["neutral.peasant", "neutral.halfling", "neutral.wolf", "haven.pikeman", "neutral.bandit", "haven.archer", "stronghold.centaur", "haven.griffin", "haven.monk", "haven.champion", "haven.radiant-spirit"],
        [Windmill, WaterWheel, Stables, CloverField, Temple, MysticalGarden, WarehouseId(ResourceType.Lumber), WarMachineFactory, Hideout, Arena, RefugeeCamp, TravelersWagon],
        ["haven.pikeman", "haven.archer", "haven.griffin", "haven.monk", "haven.champion"],
        ("tree", 2), ("farmyard", 4), ("hamlet", 1.7), ("bush", 1.4), ("flowers", 2.5), ("mountain", 0.35), ("forest", 2), ("lake", 0.7), ("crater", 0), ("outcrop", 0.4), ("rock", 0.5),
        ("dead-tree", 0.1), ("ruins", 0.3), ("fissure", 0));

    public static Kit Woodland { get; } = new(
        ["sylvan.pixie", "sylvan.satyr", "neutral.wolf", "neutral.dire-wolf", "sylvan.hunter", "sylvan.blade-dancer", "sylvan.pegasus", "sylvan.druid", "sylvan.unicorn", "sylvan.treant", "sylvan.fire-bird"],
        [FaerieRing, FountainOfYouth, MysticalGarden, ForestGlen, TreeOfKnowledge, Rainbow, WitchHut, WarehouseId(ResourceType.Lumber), Hideout, LeanTo, SkilledTeacher, WaterWheel],
        ["sylvan.pixie", "sylvan.hunter", "sylvan.pegasus", "sylvan.druid", "sylvan.unicorn"],
        ("forest", 9), ("tree", 5), ("thicket", 2.2), ("mushrooms", 1.6), ("deadwood", 1), ("relic", 1.6), ("mountain", 0.3), ("hamlet", 0.2), ("farmyard", 0.2), ("crater", 0), ("dead-tree", 0.3), ("ruins", 0.8),
        ("fissure", 0.1), ("rock", 0.6));

    public static Kit Highland { get; } = new(
        ["academy.dwarf", "neutral.wolf", "stronghold.harpy", "neutral.thane", "stronghold.wolf-rider", "stronghold.ogre", "neutral.thunder-thane", "stronghold.roc", "stronghold.thunderbird", "stronghold.behemoth"],
        [Observatory, DwarvenTreasury, StarAxis, HillFort, Windmill, WarehouseId(ResourceType.Ore), Keep, Lair, LearningStone, MarlettoTower],
        ["academy.dwarf", "stronghold.wolf-rider", "stronghold.ogre", "stronghold.roc"],
        ("mountain", 1.8), ("rock", 1.3), ("outcrop", 1.4), ("tor", 1.8), ("tree", 1.1), ("forest", 0.8), ("farmyard", 0.5), ("hamlet", 0.6), ("crater", 0.2), ("lake", 0.8), ("dead-tree", 0.3), ("skeleton", 0.2));

    public static Kit Steppe { get; } = new(
        ["stronghold.goblin", "neutral.gnoll", "neutral.wolf", "stronghold.orc", "stronghold.wolf-rider", "stronghold.centaur", "stronghold.ogre", "stronghold.roc", "stronghold.cyclops", "stronghold.behemoth"],
        [Stables, RallyFlag, TrainingGrounds, Arena, Ruins, WarMachineFactory, RefugeeCamp, TravelersWagon, Temple, WarAcademy],
        ["stronghold.goblin", "stronghold.wolf-rider", "stronghold.centaur", "stronghold.ogre", "stronghold.cyclops"],
        ("rock", 1.1), ("outcrop", 1.5), ("bush", 1.6), ("butte", 3), ("mountain", 1), ("skeleton", 1.5), ("scrub", 2), ("tree", 0.6), ("dead-tree", 0.7), ("crater", 0.3), ("fissure", 0.6), ("lake", 0.4));

    public static Kit Desert { get; } = new(
        ["neutral.gnoll", "stronghold.goblin", "neutral.bandit", "neutral.mummy", "stronghold.orc", "neutral.golden-golem", "academy.mage", "neutral.efreet", "academy.djinn", "academy.naga", "conflux.energy-elemental"],
        [Sphinx, WarriorsTomb, FountainOfYouth, StarAxis, TravelersWagon, ColosseumOfTheMagi, NagaBank, WarehouseId(ResourceType.Gold), ArtifactMerchant, MedusaStores, Marketplace],
        ["stronghold.goblin", "stronghold.orc", "stronghold.centaur", "academy.mage", "academy.djinn"],
        ("dune", 3), ("cactus", 2.4), ("scrub", 4), ("butte", 4), ("skeleton", 2), ("rock", 0.8), ("outcrop", 1.2), ("relic", 2), ("mountain", 0.8), ("tree", 0.4), ("lake", 0.4), ("pond", 0.7), ("forest", 0),
        ("dead-tree", 0.6), ("ruins", 1.6), ("crater", 0.2));

    public static Kit Canyon { get; } = new(
        ["stronghold.goblin", "stronghold.harpy", "neutral.gnoll", "stronghold.orc", "neutral.troll", "stronghold.ogre", "stronghold.centaur", "stronghold.cyclops", "stronghold.thunderbird", "stronghold.behemoth"],
        [Ruins, Lair, WarriorsTomb, RallyFlag, DwarvenTreasury, HillFort, WarehouseId(ResourceType.Ore), WarehouseId(ResourceType.Sulfur), MineralSpring, Arena],
        ["stronghold.goblin", "stronghold.orc", "stronghold.ogre", "stronghold.centaur", "stronghold.cyclops"],
        ("butte", 9), ("mountain.authored-caprock", 4), ("mountain", 1.6), ("rock", 1.2), ("outcrop", 1.6), ("cactus", 1.6), ("scrub", 2.5), ("dead-tree", 0.7), ("skeleton", 2), ("tree", 0.3), ("forest", 0),
        ("lake", 0.2), ("crater", 0.1), ("relic", 1.4), ("fissure", 1.2));

    public static Kit Marsh { get; } = new(
        ["swamp-bestiary.lizardman", "swamp-bestiary.kappa", "neutral.gnoll", "swamp-bestiary.serpent-fly", "swamp-bestiary.shaman", "swamp-bestiary.basilisk", "neutral.troll", "swamp-bestiary.wyvern", "swamp-bestiary.gorgon", "swamp-bestiary.hydra"],
        [WitchHut, Lair, MysticalGarden, FaerieRing, WaterWheel, LeanTo, MagicWell, SacrificialAltar, NagaBank, WarehouseId(ResourceType.Mercury), Corpse],
        ["swamp-bestiary.lizardman", "swamp-bestiary.serpent-fly", "swamp-bestiary.basilisk", "swamp-bestiary.wyvern"],
        ("mire", 2.5), ("marsh", 3), ("backwater", 2), ("tree", 1.4), ("mushrooms", 1.3), ("deadwood", 1.8), ("pond", 1.6), ("relic", 2), ("farmyard", 1.5), ("rock", 0.4), ("outcrop", 0.5), ("mountain", 0.4), ("shore", 2),
        ("dead-tree", 1.1), ("crater", 0));

    public static Kit Coast { get; } = new(
        ["swamp-bestiary.kappa", "neutral.halfling", "neutral.bandit", "conflux.water-spirit", "swamp-bestiary.serpent-fly", "haven.griffin", "academy.naga", "swamp-bestiary.wyvern", "academy.naga-queen", "swamp-bestiary.hydra"],
        [NagaBank, SupplyCrates, FountainOfYouth, WaterWheel, Rainbow, MedusaStores, ArtifactMerchant, Marketplace, LeanTo, Temple, Observatory],
        ["swamp-bestiary.kappa", "swamp-bestiary.serpent-fly", "haven.griffin", "academy.naga"],
        ("shore", 6), ("relic", 2.4), ("tree", 1.4), ("rock", 0.7), ("backwater", 2), ("scrub", 2.5), ("skeleton", 1.2), ("farmyard", 2), ("mountain", 0.9), ("dead-tree", 0.3), ("outcrop", 1.1), ("ruins", 1.6), ("crater", 0),
        ("forest", 1), ("lake", 0.4));

    public static Kit Snowfield { get; } = new(
        ["academy.gremlin", "neutral.wolf", "neutral.dire-wolf", "academy.gargoyle", "academy.snow-maiden", "neutral.thane", "conflux.ice-elemental", "neutral.mammoth", "academy.djinn", "academy.colossus"],
        [ManaVortex, StarAxis, LibraryOfEnlightenment, ColosseumOfTheMagi, FountainOfMagic, MagesChest, WarehouseId(ResourceType.Crystal), DwarvenTreasury, LeanTo, Observatory, ShrineId(3)],
        ["academy.gremlin", "academy.gargoyle", "academy.snow-maiden", "academy.naga"],
        ("tree", 1.8), ("forest", 1.6), ("treeline", 2), ("ice-ridge", 1.6), ("mountain", 1.3), ("rock", 0.8), ("tor", 1.2), ("dead-tree", 0.5), ("relic", 1.6), ("hamlet", 0.8), ("skeleton", 0.8), ("crater", 0.2), ("lake", 1.2));

    public static Kit Glacier { get; } = new(
        ["academy.gremlin", "neutral.dire-wolf", "conflux.water-spirit", "academy.iron-golem", "conflux.ice-elemental", "academy.snow-maiden", "neutral.mammoth", "academy.naga-queen", "academy.colossus", "academy.titan"],
        [ManaVortex, FountainOfMagic, MagesChest, WarehouseId(ResourceType.Crystal), ShrineId(3), LibraryOfEnlightenment, WarriorsTomb, Mansion, NagaBank],
        ["academy.gargoyle", "academy.snow-maiden", "academy.naga"],
        ("ice-ridge", 3), ("rock", 1.4), ("outcrop", 1.4), ("mountain", 1.5), ("ruins", 3), ("mound", 1.6), ("tor", 1.4), ("relic", 1.6), ("farmyard", 0.6), ("tree", 0.4), ("lake", 0.6));

    public static Kit TundraLand { get; } = new(
        ["neutral.gnoll", "neutral.wolf", "stronghold.goblin", "stronghold.wolf-rider", "neutral.dire-wolf", "neutral.thane", "stronghold.centaur", "neutral.mammoth", "stronghold.thunderbird", "stronghold.behemoth"],
        [Stables, RallyFlag, RefugeeCamp, Hideout, DreamTeacher, Temple, HillFort, WarehouseId(ResourceType.Ore), Lair, LearningStone, LeanTo],
        ["stronghold.goblin", "stronghold.wolf-rider", "stronghold.centaur", "stronghold.cyclops"],
        ("tor", 2.2), ("treeline", 2.4), ("mountain", 1.1), ("skeleton", 2.5), ("rock", 0.8), ("outcrop", 1), ("hamlet", 0.7), ("farmyard", 1), ("tree", 1.4), ("dead-tree", 0.4), ("bush", 1.6), ("relic", 1.2), ("lake", 0.8), ("crater", 0.1));

    public static Kit StoneRings { get; } = new(
        ["neutral.gnoll", "academy.dwarf", "conflux.wisp", "conflux.earth-spirit", "neutral.thane", "conflux.storm-elemental", "sylvan.druid", "conflux.psychic-elemental", "conflux.magic-elemental", "conflux.energy-elemental"],
        [StarAxis, DreamTeacher, GardenOfRevelation, SacrificialAltar, LibraryOfEnlightenment, Sanctuary, FountainOfMagic, ShrineId(2), ShrineId(3), Observatory, WarriorsTomb],
        ["academy.dwarf", "conflux.wisp", "sylvan.druid", "conflux.magic-elemental"],
        ("rock", 1.5), ("ruins", 6), ("tor", 2), ("mound", 2.5), ("relic", 2), ("outcrop", 1), ("mountain", 0.8), ("tree", 0.8), ("dead-tree", 0.5), ("graveyard", 2));

    public static Kit LavaLand { get; } = new(
        ["inferno.imp", "inferno.horned-demon", "inferno.hell-hound", "neutral.gog", "neutral.magog", "conflux.fire-elemental", "inferno.nightmare", "inferno.juggernaut", "neutral.efreet", "inferno.pit-fiend", "inferno.devil"],
        [ImpCache, SacrificialAltar, WarehouseId(ResourceType.Sulfur), WarMachineFactory, Arena, Lair, DragonCity, Prison, HillFort, Ruins],
        ["inferno.imp", "inferno.hell-hound", "inferno.nightmare", "inferno.pit-fiend"],
        ("volcano", 1.4), ("mountain", 1.4), ("mountain.authored-caldera", 2.4), ("rock", 1.3), ("outcrop", 1.2), ("fissure", 2.5), ("crater", 1.3), ("ruins", 3), ("mound", 2), ("dead-tree", 1.2), ("relic", 1.4), ("skeleton", 1.5),
        ("lake", 0.5), ("tree", 0.2), ("farmyard", 0.6), ("hamlet", 0.5));

    public static Kit Cursed { get; } = new(
        ["necropolis.skeleton", "necropolis.zombie", "necropolis.ghoul", "necropolis.wight", "neutral.specter", "neutral.banshee", "necropolis.vampire", "necropolis.death-weaver", "necropolis.dark-knight", "necropolis.lich", "necropolis.bone-dragon"],
        [Churchyard, Crypt, WarriorsTomb, Mansion, Corpse, SacrificialAltar, WitchHut, Sanctuary, ShrineId(3), Prison, DenOfThieves],
        ["necropolis.skeleton", "necropolis.ghoul", "necropolis.vampire", "necropolis.lich"],
        ("graveyard", 3), ("blight", 3), ("dead-tree", 1.6), ("deadwood", 1.8), ("bones", 2), ("ruins", 2.5), ("mire", 0.8), ("mountain", 0.9), ("skeleton", 1.4), ("rock", 0.7), ("outcrop", 0.7), ("tree", 0.4), ("crater", 0.4),
        ("hamlet", 0.8), ("lake", 0.6));

    public static Kit Wastes { get; } = new(
        ["neutral.gnoll", "necropolis.skeleton", "neutral.bandit", "neutral.gog", "necropolis.ghoul", "neutral.troll", "dungeon.dark-raider", "dungeon.manticore", "swamp-bestiary.wyvern", "dragon-utopia.green-dragon"],
        [Ruins, WarriorsTomb, Corpse, Lair, Hideout, WarehouseId(ResourceType.Sulfur), DenOfThieves, RefugeeCamp, Churchyard, Crypt],
        ["necropolis.skeleton", "stronghold.orc", "dungeon.dark-raider", "dungeon.manticore"],
        ("dead-tree", 1.4), ("crater", 1.6), ("butte", 2), ("rock", 1), ("outcrop", 1.1), ("skeleton", 3), ("bones", 2.4), ("blight", 2), ("mountain", 1), ("ruins", 1.8), ("scrub", 1.6), ("relic", 1.4), ("graveyard", 0.5),
        ("tree", 0.2), ("lake", 0.2), ("hamlet", 0.5));

    /// <summary>Where dragons came to die: bones first, and dragons still.</summary>
    public static Kit Bonefield { get; } = new(
        ["necropolis.skeleton", "necropolis.skeleton-warrior", "necropolis.ghoul", "neutral.specter", "necropolis.vampire", "dragon-utopia.dragonyte", "dragon-utopia.haspid", "dragon-utopia.faerie-dragon", "necropolis.bone-dragon", "dragon-utopia.red-dragon"],
        [DragonCity, WarriorsTomb, Crypt, SacrificialAltar, Lair, Sanctuary, Mansion, Corpse, ShrineId(3), WarehouseId(ResourceType.Gold)],
        ["necropolis.skeleton", "necropolis.ghoul", "dungeon.manticore", "dragon-utopia.dragonyte"],
        ("skeleton", 12), ("bones", 6), ("crater", 1.6), ("butte", 1.6), ("mountain.authored-fang", 3), ("dead-tree", 1.1), ("rock", 0.8), ("outcrop", 0.9), ("graveyard", 0.6), ("blight", 1), ("tree", 0), ("lake", 0.1),
        ("hamlet", 0), ("ruins", 1.6));

    public static Kit Coalfield { get; } = new(
        ["dungeon.troglodyte", "academy.dwarf", "academy.dwarf-defender", "neutral.bandit", "academy.iron-golem", "neutral.gog", "neutral.golden-golem", "inferno.juggernaut", "dungeon.manticore", "conflux.void-elemental"],
        [WarehouseId(ResourceType.Ore), DwarvenTreasury, WarMachineFactory, AbandonedMineId(ResourceType.Ore), HillFort, RefugeeCamp, Hideout, LearningStone, WarAcademy],
        ["academy.dwarf", "dungeon.troglodyte", "academy.gargoyle", "inferno.juggernaut"],
        ("ruins", 5), ("relic", 4), ("farmyard", 2), ("hamlet", 2), ("rock", 1.2), ("outcrop", 1), ("mound", 2.4), ("mountain", 1.2), ("mountain.authored-seam", 3), ("crater", 0.6), ("tree", 0.3), ("dead-tree", 0.8), ("volcano", 0), ("lake", 0.4));

    public static Kit Cavern { get; } = new(
        ["dungeon.troglodyte", "dungeon.scout", "dungeon.medusa", "dungeon.minotaur", "neutral.jungle-horror", "dungeon.dark-raider", "dungeon.shadow-mistress", "dungeon.beholder", "dungeon.manticore", "dungeon.shadow-horror"],
        [MedusaStores, DwarvenTreasury, ImpCache, AbandonedMineId(ResourceType.Gold), AbandonedMineId(ResourceType.Ore), Prison, DenOfThieves, SacrificialAltar, Crypt, LibraryOfEnlightenment, Mansion],
        ["dungeon.troglodyte", "dungeon.minotaur", "dungeon.dark-raider", "dungeon.beholder"],
        ("mushrooms", 2), ("pillars", 2), ("rock", 1.3), ("outcrop", 1), ("mountain", 1.4), ("ruins", 2.6), ("mound", 1.6), ("blight", 0.7), ("relic", 1.4), ("skeleton", 1), ("fissure", 1.2), ("lake", 1.6), ("tree", 0.3), ("dead-tree", 0.2),
        ("crater", 0.3));

    /// <summary>The land of a fallen kingdom: its walls, halls and roadside stones.</summary>
    public static Kit OldKingdom { get; } = new(
        ["neutral.wolf", "necropolis.skeleton", "neutral.bandit", "neutral.specter", "conflux.water-spirit", "neutral.golden-golem", "haven.monk", "academy.naga", "haven.champion", "conflux.magic-elemental", "haven.radiant-spirit"],
        [Temple, LibraryOfEnlightenment, University, Keep, WarriorsTomb, Sanctuary, FountainOfYouth, TreeOfKnowledge, Churchyard, ArtifactMerchant, StarAxis],
        ["haven.pikeman", "haven.archer", "haven.monk", "haven.champion"],
        ("ruins", 9), ("wall", 1.2), ("relic", 5), ("tree", 1.2), ("forest", 1), ("backwater", 2.2), ("hamlet", 1), ("rock", 0.6), ("outcrop", 0.6), ("mountain", 0.5), ("thicket", 1.4), ("lake", 1), ("crater", 0), ("dead-tree", 0.6));

    private const string SkilledTeacher = Gazebo;
}
