using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Scenarios;

/// <summary>
/// Sandbox for towns (ADR-046, ADR-758): a Haven town for Blue and an Inferno town for Red, each with its town hall, fort, two tier-1
/// dwellings and a gold mine; a garrisoned neutral Necropolis town between them, and a road joining the first two. Haven's fields give way to
/// open pasture, a river that runs around the dead town into a marsh, and the slag and lava of Inferno. Each side has a matching set of sites.
/// </summary>
public static class TownsScenario
{
    public const string Name = "Two Towns";

    public const int Width = 32;
    public const int Height = 22;

    /// <summary>Fields in the west, a hill in the north, slag and lava in the east, cursed ground and a marsh around the dead town.</summary>
    private static readonly string[] Ground =
    [
        "hhhhhggggffffhhhhhhhrkkkkoolllll",
        "hhhhgggggffffhhhhhhhrkkkooolllll",
        "hhgggggggfffffhhhhhrrkkkolllllll",
        "hggggggggfffffghhhrrrkkoolllllll",
        "gggggggggggffgghhhrrrkllllllllll",
        "ggggggggggggggggghrrrkllllllllll",
        "gggggggggggggggggggrrrllolllllll",
        "gggggggggggggggggggrrrllllllllll",
        "ggggggggggggggggggggrrrlklllllll",
        "ggggggggggggggggggggdrrkklllllll",
        "gggggggggggggggggggddrrkkollllll",
        "gggggggggggggggggdddddrroooollll",
        "ggggggggggggccccccccdrroooolllll",
        "gggggggggggmcccccccccrrooookllll",
        "ggggggggggmmccccccccccrooookklll",
        "ggggggggggmmccccccccccrrkkkkllll",
        "fgggggggggmmcccccccccrrooookllll",
        "ffgggggggmmcccccccccccrooookklll",
        "fffggggggmmccccccccccccrkkkkllll",
        "fffffgggmmmccccccccccccckkkkkwww",
        "ffffffggmmcccccccccccccckkkkkwww",
        "ffffffffmmmcccccccccccckkkkkoooo",
    ];

    public static GameState Create(ContentCatalogs? content = null)
    {
        var sketch = new MapSketch(
            content ?? ContentCatalogs.Default,
            Name,
            "Haven's fields and Inferno's furnaces share one road. Grimhollow lies dead between them, and whoever opens its gate commands both. Defeat the other side.",
            Ground);

        // The road, paved where it bridges the river, a track on each side to its mines, and what is left of the dead town's street.
        sketch.Road(RoadType.Dirt, (4, 9), (4, 10), (14, 10));
        sketch.Road(RoadType.Gravel, (15, 10), (17, 10));
        sketch.Road(RoadType.Dirt, (18, 10), (27, 10), (27, 9));
        sketch.Road(RoadType.Dirt, (4, 11), (4, 13), (5, 14), (5, 19), (4, 20));
        sketch.Road(RoadType.Dirt, (27, 11), (27, 13), (26, 14), (26, 19), (27, 20));
        sketch.Road(RoadType.Cobblestone, (12, 15), (12, 18), (13, 19), (19, 19), (20, 18), (20, 17));
        sketch.River(RiverType.Clear, (16, 3), (15, 4), (15, 7), (16, 8), (16, 11), (12, 11), (11, 12), (11, 17), (10, 18), (9, 19), (9, 21));

        var players = new[]
        {
            new Player(new PlayerId(0), "Blue", isHuman: true),
            new Player(new PlayerId(1), "Red", isHuman: true),
        };
        var (blue, red) = (players[0].Id, players[1].Id);
        var heroes = new[]
        {
            new Hero(new HeroId(1), "Orrin", blue, new MapPosition(4, 9),
                Army.Of(new(BuiltInCreatures.Pikeman, 20), new(BuiltInCreatures.Archer, 10)), attack: 2, defense: 1),
            new Hero(new HeroId(2), "Sandro", red, new MapPosition(Width - 5, 9),
                Army.Of(new(BuiltInCreatures.HornedDemon, 23), new(BuiltInCreatures.HellHound, 9)), attack: 1, defense: 2),
        };

        foreach (var town in new[] { sketch.AddTown(TownIds.Haven, 1, 2, blue, "Castlebridge"), sketch.AddTown(TownIds.Inferno, 24, 2, red, "Ashgate") })
        {
            sketch.OpenFirstDwellings(town);
        }

        var neutral = sketch.AddTown(TownIds.Necropolis, 13, 12, null, "Grimhollow");
        neutral.Garrison.Set(0, new CreatureStack("necropolis.skeleton", 24));
        neutral.Garrison.Set(1, new CreatureStack("necropolis.ghoul", 6));

        sketch.Mine(ResourceType.Gold, 1, 12, blue);
        sketch.Mine(ResourceType.Gold, 28, 12, red);
        sketch.Mine(ResourceType.Lumber, 10, 2);
        sketch.Mine(ResourceType.Ore, 19, 2);
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Lumber), 8, 8);
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Ore), 23, 8);
        sketch.Monster(BuiltInCreatures.Wolf, 15, 16, 6, GuardDisposition.Aggressive);

        Sites(sketch);
        West(sketch);
        Middle(sketch);
        East(sketch);
        return sketch.Build(players, heroes);
    }

    /// <summary>The wolves' find and a tomb by the dead town for whoever comes first, then a matching set for each side (ADR-758).</summary>
    private static void Sites(MapSketch sketch)
    {
        sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 16, 5);
        sketch.Place(BuiltInMapObjects.WarriorsTomb, 15, 20);

        sketch.Mine(ResourceType.Crystal, 2, 18, guard: new GuardStack(BuiltInCreatures.Wolf, 14));
        sketch.Place(BuiltInMapObjects.WaterWheel, 9, 16);
        sketch.Place(BuiltInMapObjects.LearningStone, 9, 12);
        sketch.Place(BuiltInMapObjects.TreasureChest, 7, 20);
        sketch.Place(BuiltInMapObjects.Campfire, 0, 14);
        sketch.Place(BuiltInMapObjects.SupplyCrates, 9, 6);
        sketch.Place(BuiltInMapObjects.TravelersWagon, 9, 11);
        sketch.Place(BuiltInMapObjects.LeanTo, 0, 21);
        sketch.Sign(8, 9, "East: the bridge, then Ashgate. South: Grimhollow. Its gate is on the far side, and it is open to nobody living.");

        sketch.Mine(ResourceType.Mercury, 27, 18, guard: new GuardStack(BuiltInCreatures.Wolf, 14));
        sketch.Place(BuiltInMapObjects.Windmill, 21, 16).WithOrientation(new Orientation(0, mirrored: true));
        sketch.Place(BuiltInMapObjects.LearningStone, 22, 12);
        sketch.Place(BuiltInMapObjects.TreasureChest, 24, 20);
        sketch.Place(BuiltInMapObjects.Campfire, 31, 14);
        sketch.Place(BuiltInMapObjects.SupplyCrates, 22, 6);
        sketch.Place(BuiltInMapObjects.TravelersWagon, 22, 11);
        sketch.Place(BuiltInMapObjects.LeanTo, 31, 21);
        sketch.Sign(23, 9, "West: the bridge, then Castlebridge. South: Grimhollow. Its gate is on the far side, and it is open to nobody living.");
    }

    /// <summary>Haven's side (ADR-554, ADR-758): an orchard behind the town, hedged fields along the road, a farm on the track, woods by the cavern.</summary>
    private static void West(MapSketch sketch) => sketch.Scenery(
        ("tree.pine-2", 0, 0), ("tree.pair", 2, 0), ("farmyard.harvest-orchard", 5, 0), ("tree.small", 0, 9),
        ("thicket.authored-verge-hedge", 6, 11), ("farmyard.harvest-wheat", 6, 12), ("farmyard.authored-verge-flax", 0, 10), ("relic.authored-verge-milestone", 3, 10),
        ("farmyard.harvest-stooks", 2, 16), ("hamlet.faction-haven", 6, 15), ("farmyard.harvest-plough", 7, 14),
        ("tree.grove", 0, 18), ("tree.pair", 5, 20), ("thicket.authored-woodlot-ants", 0, 16));

    /// <summary>The hill between the mines, the pasture along the river, the graves and the marsh around Grimhollow.</summary>
    private static void Middle(MapSketch sketch) => sketch.Scenery(
        ("forest.medium", 12, 0), ("mountain.small", 16, 0), ("relic.timber-stack", 9, 3), ("thicket.authored-woodlot-coppice", 9, 1),
        ("relic.ivy-dolmen", 12, 7), ("farmyard.hay-hurdle", 12, 9), ("farmyard.authored-verge-trough", 18, 8), ("tree.small", 14, 6), ("outcrop.granite-erratic", 18, 5),
        ("graveyard.leaning-graves", 21, 15), ("dead-tree.twisted-1", 23, 18), ("graveyard.broken-rails", 13, 20), ("graveyard.cross-barrow", 14, 21),
        ("graveyard.graveyard-gate", 18, 20), ("graveyard.chapel-fall", 18, 21), ("hamlet.faction-necropolis", 20, 19), ("blight.lace-willow", 11, 20),
        ("marsh.weeping-willow", 8, 19), ("relic.flooded-arch", 10, 20), ("marsh.antler-mire", 10, 14));

    /// <summary>Inferno's side (ADR-554, ADR-758): the workings of the ore mine, a furnace village and a casting yard on the track, a cinder cone.</summary>
    private static void East(MapSketch sketch) => sketch.Scenery(
        ("relic.authored-delve-grading", 22, 0), ("relic.authored-delve-rail", 22, 3), ("ruins.authored-cinder-dome", 25, 0), ("outcrop.volcanic-teeth", 28, 0),
        ("skeleton.elder-dragon", 30, 0), ("relic.authored-cinder-teeth", 31, 9), ("deadwood.authored-cinder-hedge", 24, 14), ("hamlet.faction-inferno", 24, 11),
        ("farmyard.authored-cinder-casting", 23, 16), ("mountain.authored-caldera", 29, 15), ("outcrop.authored-cinder-clinker", 28, 10),
        ("dead-tree.stand", 30, 19), ("outcrop.iron-nodules", 25, 21), ("outcrop.split-quartzite", 25, 19));
}
