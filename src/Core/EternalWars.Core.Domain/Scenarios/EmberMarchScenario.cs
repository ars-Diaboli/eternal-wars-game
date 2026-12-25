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
/// The shipped two-player map of the vertical slice (ADR-114, ADR-758): <b>Ember March</b>, 36 × 30, Haven (Blue, a person) against Inferno
/// (Red, the computer). Each side has its town on native ground, a gold, lumber and ore mine, its rare-resource mine behind a guard, a map
/// dwelling, a weekly provider, a robbers' hideout and some loot. A rock ridge splits the map: the ground breaks up from Haven's fields to its
/// foot and turns to slag and lava behind it. The road crosses it through the guarded middle pass, and a narrow northern pass holds a Major
/// artifact and a stronger guard. A brook runs west from the ridge and a lava stream towards it from the east, each crossed by the lane that
/// joins its side's south to the road. Default victory: defeat the enemy (no towns and no heroes).
/// </summary>
public static class EmberMarchScenario
{
    public const string Name = "Ember March";

    public const int Width = 36;
    public const int Height = 30;

    /// <summary>The middle and northern gaps in the ridge (columns <see cref="RidgeLeft"/> and <see cref="RidgeLeft"/> + 1).</summary>
    public const int RidgeLeft = 17;

    /// <summary>
    /// Fields, foothills, the ridge with its northern pass (rows 3–4) and middle pass (rows 14–16, all in the wolves' zone of control), slag and
    /// lava. Dirt, rough, rocky ground, wasteland and coal slag cost the same to cross. Only on its own lava does Inferno walk cheaper.
    /// </summary>
    private static readonly string[] Ground =
    [
        "hhhgggggghhhhhkk####kkklllooolllwwww",
        "hhggggggghhhhkkk###kkkllllooollllwww",
        "ggggggggggghghkkk##kkollllllllllllww",
        "gggggggggggghhrrrddkkoolllllllllllll",
        "gggggggggggggdrrrddkkkoollllllllllll",
        "gggggggggggggdrrk##kkkkolllllllllllo",
        "gggggggggggghrrrk##kkkkllllllllllllo",
        "ggggggggggghhrrrk##kkkolollllllllllo",
        "fffgggggggghhhhkk##kkoooollllllllllo",
        "ffffgggggggghhrrk##ookloolllllllllll",
        "fffffgggggggghrrr##oooloollllllllllk",
        "ffffgggggggggddrr##ooolkollllllllllk",
        "fffggggggggggdddr##ooooolklllllllllk",
        "gggggggggggggddrr##oooollklllllllllk",
        "ggggggggggggggddrddkkoollllllllllllk",
        "ggggggggggggggddrddkkkolkllllllllllo",
        "gggggggggggggddrrddkkkkollllllllllww",
        "gggggggggggggghhk##kkkwwllllllllllww",
        "gggggggggggggghhk##kkkwllllllllllwww",
        "ggggggggggggghhkk##kkkllllllllllllww",
        "gggggggggggghhkkk##kkkkollllllllllll",
        "ggggggggggghhhhkk##kkkoollllllllllll",
        "gggggggggghhhhhkk##kkooollllllllllll",
        "mmggggggggghhhkkk##kkoollllllllllllo",
        "mmggggggfffhhhddk###kkoollllllllllll",
        "ffggggfffffffhhdk###kkkoolllllllllll",
        "fffgggffffffffdd###kkkkoollllllwwlll",
        "ffffgfffffffffdkk##kkkoooollllwwwwll",
        "ffffggfffffffhhkk##kkkolloooollwwwwl",
        "fffgggfffffffhhhk##kkkkooooolllwwwll",
    ];

    public static GameState Create(ContentCatalogs? content = null)
    {
        content ??= ContentCatalogs.Default;
        var sketch = new MapSketch(
            content,
            Name,
            "Haven holds the green west, Inferno the burning east. One road crosses the ridge; a narrow pass in the north guards a relic of the old war. Defeat the other side.",
            Ground);

        // The road: from Castlebridge's gate south to row 15, then east through the middle pass to the square below Ashgate's gate.
        sketch.Road(RoadType.Cobblestone, (5, 9), (5, 15), (12, 15));
        sketch.Road(RoadType.Dirt, (13, 15), (22, 15));
        sketch.Road(RoadType.Cobblestone, (23, 15), (30, 15));

        // A lane of twelve tiles on each side, over a stream, to the mines in the south.
        sketch.Road(RoadType.Gravel, (7, 16), (7, 23), (6, 24), (6, 26), (5, 27));
        sketch.Road(RoadType.Gravel, (28, 16), (28, 22), (27, 23), (27, 26), (26, 27));
        sketch.River(RiverType.Clear, (12, 22), (10, 22), (9, 21), (6, 21), (5, 22), (5, 23), (3, 23), (2, 24), (0, 24));
        sketch.River(RiverType.Lava, (29, 22), (26, 22), (25, 23), (22, 23), (21, 22), (20, 22));

        var players = new[]
        {
            new Player(new PlayerId(0), "Blue", isHuman: true),
            new Player(new PlayerId(1), "Red", isHuman: false),
        };
        var (blue, red) = (players[0].Id, players[1].Id);

        // Towns: entrance at top-left + (3, 6). Castlebridge's gate is (5, 8), Ashgate's (30, 14); both heroes start on the road below.
        foreach (var town in new[] { sketch.AddTown(TownIds.Haven, 2, 2, blue, "Castlebridge"), sketch.AddTown(TownIds.Inferno, 27, 8, red, "Ashgate") })
        {
            sketch.OpenFirstDwellings(town);
        }

        var heroes = new[]
        {
            sketch.AddHero(1, blue, 5, 9, "haven.gerrit", Army.Of(new(BuiltInCreatures.Pikeman, 18), new(BuiltInCreatures.Archer, 8))),
            sketch.AddHero(2, red, 30, 15, "inferno.zarduk", Army.Of(new(BuiltInCreatures.HornedDemon, 20), new(BuiltInCreatures.HellHound, 7))),
        };

        // Each side: gold, lumber and ore near home, its rare resource behind a guard.
        sketch.Mine(ResourceType.Gold, 2, 18, blue);
        sketch.Mine(ResourceType.Lumber, 10, 3);
        sketch.Mine(ResourceType.Ore, 9, 11);
        sketch.Mine(ResourceType.Crystal, 3, 25, guard: new GuardStack(BuiltInCreatures.Wolf, 14));
        sketch.Mine(ResourceType.Gold, 31, 3, red);
        sketch.Mine(ResourceType.Lumber, 24, 25);
        sketch.Mine(ResourceType.Ore, 23, 10);
        sketch.Mine(ResourceType.Mercury, 32, 24, guard: new GuardStack(BuiltInCreatures.Wolf, 14));

        // Shared rare mines in the middle, south of the pass.
        sketch.Mine(ResourceType.Sulfur, 14, 21, guard: new GuardStack("neutral.bandit", 10));
        sketch.Mine(ResourceType.Crystal, 20, 7, guard: new GuardStack("neutral.bandit", 10));

        // Map dwellings of the side's tier-2 line (base creatures, ADR-073).
        sketch.Dwelling("haven.archer", 10, 20);
        sketch.Dwelling("inferno.hell-hound", 24, 4);

        // Loot on each side.
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Lumber), 8, 9);
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Ore), 3, 13);
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Gold), 11, 16);
        sketch.Place(BuiltInMapObjects.TreasureChest, 7, 24);
        sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 12, 7);
        sketch.Place(BuiltInMapObjects.Campfire, 1, 22);
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Lumber), 27, 20);
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Ore), 34, 18);
        sketch.Place(BuiltInMapObjects.PileId(ResourceType.Gold), 24, 14);
        sketch.Place(BuiltInMapObjects.TreasureChest, 27, 5);
        sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 23, 22);
        sketch.Place(BuiltInMapObjects.Campfire, 34, 27);

        // The passes: the middle one is guarded on the road; the northern one hides a Major artifact behind stronger troops.
        sketch.Monster(BuiltInCreatures.Wolf, 24, RidgeLeft, 15, GuardDisposition.Aggressive);
        sketch.Monster("neutral.troll", 8, RidgeLeft + 1, 3);
        sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Major), RidgeLeft, 4);

        // Learning by the passes.
        sketch.WitchHut(13, 12, BuiltInSkills.Logistics, BuiltInSkills.Armor);
        var sphinx = (Sphinx)sketch.Place(BuiltInMapObjects.Sphinx, 21, 17);
        sphinx.Riddle = new Riddle("I burn without fire and fall without wings. What am I?", "A falling star", "A torch", "A hawk");
        sketch.Place(BuiltInMapObjects.LearningStone, 14, 26);
        sketch.Place(BuiltInMapObjects.LearningStone, 21, 26);

        WayStops(sketch);
        West(sketch);
        Ridge(sketch);
        East(sketch);
        return sketch.Build(players, heroes);
    }

    /// <summary>
    /// The smaller sites and finds, a matching set for each side (ADR-758): a weekly provider and a spring or a rally flag by the stream, a robbers'
    /// hideout in the far corner, crates behind the town, a wagon short of the pass, a poor find in the wilds and a signpost at the lane.
    /// </summary>
    private static void WayStops(MapSketch sketch)
    {
        sketch.Place(BuiltInMapObjects.WaterWheel, 8, 22);
        sketch.Place(BuiltInMapObjects.MineralSpring, 3, 21);
        sketch.Place(BuiltInMapObjects.Hideout, 0, 25);
        sketch.Place(BuiltInMapObjects.SupplyCrates, 1, 8);
        sketch.Place(BuiltInMapObjects.TravelersWagon, 13, 16);
        sketch.Place(BuiltInMapObjects.LeanTo, 1, 29);
        sketch.Sign(8, 16, "North: Castlebridge. South: the mill and the crystal cavern. East: the ridge, and wolves on the road.");

        sketch.Place(BuiltInMapObjects.Windmill, 29, 24);
        sketch.Place(BuiltInMapObjects.RallyFlag, 24, 20);
        sketch.Place(BuiltInMapObjects.Hideout, 30, 0);
        sketch.Place(BuiltInMapObjects.SupplyCrates, 35, 13);
        sketch.Place(BuiltInMapObjects.TravelersWagon, 21, 14);
        sketch.Place(BuiltInMapObjects.LeanTo, 33, 29);
        sketch.Sign(26, 16, "North: Ashgate. South: the sawmill and the quicksilver works. West: the ridge, and wolves on the road.");
    }

    /// <summary>Haven's side (ADR-554, ADR-758): orchards and fields along the road, a smithy at the ore yard, a cider village, woods in the corners.</summary>
    private static void West(MapSketch sketch) => sketch.Scenery(
        ("tree.wood", 7, 0), ("tree.grove", 10, 0), ("tree.pair", 0, 0), ("farmyard.skep-shelter", 3, 0), ("farmyard.harvest-cherry-tree", 5, 0),
        ("farmyard.harvest-apple-tree", 0, 3), ("tree.pine-2", 0, 6), ("thicket.authored-woodlot-coppice", 9, 2), ("relic.timber-stack", 9, 3),
        ("relic.chopping-block", 12, 2), ("forest.medium", 0, 9), ("tree.pine-1", 12, 9),

        // The road and the ore yard.
        ("hamlet.authored-workshop-haven", 9, 9), ("farmyard.authored-verge-wheel", 11, 10), ("farmyard.harvest-kitchen-garden", 6, 13),
        ("farmyard.harvest-wheat", 0, 13), ("thicket.authored-verge-hedge", 0, 15), ("relic.authored-verge-milestone", 6, 16),

        // The lane south.
        ("hamlet.faction-haven", 8, 17), ("farmyard.harvest-stooks", 1, 16), ("farmyard.authored-verge-hurdle", 5, 20), ("relic.ivy-dolmen", 0, 20),
        ("marsh.weeping-willow", 10, 23), ("marsh.reed-shingle", 2, 23),

        // The southern woods.
        ("forest.large", 7, 25), ("deadwood.authored-woodlot-hollow", 11, 24), ("thicket.authored-woodlot-fairy", 11, 28), ("tree.grove", 6, 28), ("outcrop.moss-basin", 12, 27));

    /// <summary>Both feet of the ridge: a castle broken in the old war on Haven's side, scree and split rock along the wall.</summary>
    private static void Ridge(MapSketch sketch) => sketch.Scenery(
        ("rock.medium", 14, 0), ("ruins.authored-gatehouse", 13, 5), ("wall.authored-breach", 13, 9), ("outcrop.authored-tilted", 15, 10), ("tree.small", 13, 18),
        ("outcrop.split-quartzite", 16, 19), ("bush.small", 15, 24), ("outcrop.folded-gneiss", 16, 24), ("outcrop.karst-needles", 16, 28),
        ("outcrop.iron-nodules", 20, 1), ("outcrop.authored-delve-scree", 19, 6), ("outcrop.split-quartzite", 19, 17), ("outcrop.karst-needles", 19, 20),
        ("outcrop.folded-gneiss", 20, 24), ("outcrop.rockfall-chute", 19, 28));

    /// <summary>Inferno's side (ADR-554, ADR-758): slag and coal at the ore yard, a furnace village, a cinder cone that feeds the lava stream, old bones.</summary>
    private static void East(MapSketch sketch) => sketch.Scenery(
        ("relic.authored-delve-grading", 19, 10), ("relic.authored-delve-rail", 19, 13), ("hamlet.authored-workshop-inferno", 23, 8),
        ("outcrop.authored-cinder-clinker", 26, 9),

        // The north: wreckage of the war and the skull of a dragon.
        ("skeleton.elder-dragon", 33, 0), ("outcrop.volcanic-teeth", 29, 0), ("ruins.authored-cinder-dome", 26, 1), ("outcrop.obsidian-scree", 23, 1),
        ("outcrop.roped-lava", 35, 6), ("outcrop.basalt-pipes", 35, 10), ("relic.authored-cinder-teeth", 29, 6),

        // The lane south.
        ("hamlet.faction-inferno", 25, 17), ("deadwood.authored-cinder-hedge", 29, 17), ("outcrop.authored-cinder-sulfur", 32, 17),
        ("deadwood.authored-cinder-cast", 35, 16), ("mountain.authored-caldera", 30, 20), ("outcrop.authored-caldera", 34, 21),
        ("outcrop.authored-cinder-glass", 25, 24), ("bones.small", 24, 24),

        // The waste in the south.
        ("skeleton.coilwyrm", 30, 26), ("ruins.authored-delve-ovens", 26, 28), ("thicket.charred-fork", 24, 28), ("outcrop.volcanic-teeth", 35, 28));
}
