using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Scenarios;

/// <summary>
/// The second shipped arena map (ADR-180, ADR-758): <b>Frostfang Pass</b>, 24 × 31, two players and no towns. A Haven mage (Blue, the snowy
/// north) and a Necropolis mage (Red, the wasted south) buy their armies at map dwellings with the gold lying about, and gather spells, skills
/// and Pandora's Boxes. Sites and rock mirror each other top to bottom, the ground and the scenery are each side's own; the combat place
/// (attacker from the north) is sealed in the ridge.
/// </summary>
public static class FrostfangPassScenario
{
    public const string Name = "Frostfang Pass";

    /// <summary>Snow, with ice and rocky ground at the foot of the ridge. Its rock mirrors the south's.</summary>
    private static readonly string[] North =
    [
        "ssssssssssssssssssssssss",
        "ssssssssssssssssssssssss",
        "ssssssssssssssssssssssss",
        "#ssssssssssssssssssssss#",
        "ssssssssssssssssssssssss",
        "ssssss#ssssssssss#ssssss",
        "##ssssssssssssssssssss##",
        "ssssssssssssssssssssssss",
        "ssssssssssssssssssssssss",
        "ssssssssssssssssssssssss",
        "ssssiiss#iiiisss#sssssss",
        "ssssiisssiiiissssssssss#",
        "sss#iiiss##iiikkksssss##",
    ];

    /// <summary>
    /// The ridge between the halves, five rows so that a hero cannot see across it: the combat place's two cells (column 11), and on each side of
    /// it a hollow closed in by rock where the mountains stand.
    /// </summary>
    private static readonly string[] Ridge =
    [
        "########################",
        "##ssssss###s###ssssssss#",
        "##kkkkkk###s###kkkkkkkk#",
        "##rrrrrr#######rrrrrrrr#",
        "########################",
    ];

    /// <summary>Waste, with dry rubble at the foot of the ridge and cursed ground around the crypts.</summary>
    private static readonly string[] South =
    [
        "www#rrrww##wwwrrrkwwww##",
        "wwwwrrrwwwwwwwrrrkkwwww#",
        "wwwwrrww#wwwwwww#wwwwrrr",
        "wwwwwwwwwwwwwwwwwwwwwrrr",
        "wwwwwwwwwwwwwwwwwwwwwwww",
        "wwwwwwwwwwwwwwwwwwwwwwww",
        "##wwwwwwwwwwwwwwwwwwww##",
        "wccwww#wwwwwwwkkw#wwwrrr",
        "wccwwwrrrwwwwkkkkwwwwrrr",
        "#ccwwrrrrwwwwwwwwwwwwww#",
        "ccccwwwwwwwwwwwwwwwwcccc",
        "cwwwwwwwwwwwwwwwwwwwcwwc",
        "cccwwwwwwwwwwwwwwwwwwccc",
    ];

    /// <summary>One side's troops: its starting army, the map dwellings (tiers 2, 3, 2 and 4) and the creatures in its Pandora's Box.</summary>
    private sealed record Faction(string Hero, Army Army, string[] Dwellings, CreatureStack BoxStack);

    public static GameState Create(ContentCatalogs? content = null)
    {
        var sketch = new MapSketch(
            content ?? ContentCatalogs.Default,
            Name,
            "Arena. A Haven mage holds the frozen north, a Necropolis mage the wasted south; neither has a town. Buy an army at the dwellings with the gold lying about, learn what the shrines and huts teach, and meet in the pass on the second day.",
            [.. North, .. Ridge, .. South]);
        var players = new[] { new Player(new PlayerId(0), "Blue", isHuman: true), new Player(new PlayerId(1), "Red", isHuman: false) };
        var heroes = new List<Hero>();

        sketch.Place(BuiltInMapObjects.VerticalCombatPlace, 11, 14);
        Side(players[0].Id, 1, new Faction(
            "haven.ansel",
            Army.Of(new(BuiltInCreatures.Footman, 30), new(BuiltInCreatures.Archer, 10)),
            ["haven.archer", "haven.griffin", "haven.zealot", "haven.lancer"],
            new CreatureStack("haven.monk", 5)));
        sketch.Mirror = MirrorAxis.Y;
        Side(players[1].Id, 2, new Faction(
            "necropolis.kael",
            Army.Of(new("necropolis.skeleton", 33), new("necropolis.wight", 10)),
            ["necropolis.wight", "necropolis.vampire", "necropolis.ghoul", "necropolis.lich"],
            new CreatureStack("necropolis.death-weaver", 5)));

        // Scenery after both sides' sites, so that adding a piece moves no site's number. None lengthens a hero's way from its start to a site.
        sketch.Mirror = MirrorAxis.None;
        Snow(sketch);
        Waste(sketch);
        return sketch.BuildArena(players, heroes);

        void Side(PlayerId owner, int hero, Faction faction)
        {
            sketch.StartZone(owner, 0, 0, North[0].Length, North.Length);
            heroes.Add(sketch.AddHero(hero, owner, 11, 3, faction.Hero, faction.Army));
            sketch.Dwelling(faction.Dwellings[0], 1, 1);
            sketch.Dwelling(faction.Dwellings[1], 5, 1);
            sketch.Dwelling(faction.Dwellings[2], 16, 1);
            sketch.Dwelling(faction.Dwellings[3], 20, 1);
            sketch.Pile(ResourceType.Gold, 9, 5, 3000);
            sketch.Pile(ResourceType.Gold, 14, 5, 3000);
            sketch.Pile(ResourceType.Gold, 11, 10, 4000);
            sketch.Place(BuiltInMapObjects.WarMachineFactory, 10, 6);
            sketch.Place(BuiltInMapObjects.ShrineId(2), 3, 4);
            sketch.Place(BuiltInMapObjects.ShrineId(1), 19, 4);
            sketch.Box(1, 8, new BoxContents { Attack = 2, Defense = 1 }, new CreatureStack(BuiltInCreatures.Wolf, 15));
            sketch.Box(22, 8, new BoxContents { Creatures = [faction.BoxStack] }, new CreatureStack("neutral.bandit", 12));
            sketch.Box(7, 11, new BoxContents { Experience = 2500 });
            sketch.WitchHut(14, 9, BuiltInSkills.Tactics, BuiltInSkills.Armor);
            sketch.Place(BuiltInMapObjects.StarAxis, 5, 8);
            sketch.Place(BuiltInMapObjects.MarlettoTower, 17, 8);
            sketch.Place(BuiltInMapObjects.LearningStone, 19, 11);
            sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 13, 3);
            sketch.Monster("neutral.troll", 7, 2, 11);
            sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Major), 1, 12);
        }
    }

    /// <summary>
    /// The north (ADR-554, ADR-758): spruces shelter the two western dwellings, boulders and fallen birches lie by the eastern ones; a glacier and a
    /// frozen fall come down from the ridge, where the snowy peaks stand, and ice cutters work at its foot.
    /// </summary>
    private static void Snow(MapSketch sketch) => sketch.Scenery(
        ("treeline.spruce-bowl", 0, 0), ("treeline.fir-saddle", 2, 0), ("tree.pine-3", 0, 2), ("relic.authored-winter-fence", 5, 0), ("tree.grove", 8, 0),
        ("hamlet.alpine-home", 10, 0), ("outcrop.authored-moraine", 14, 0), ("tor.glacial-erratic", 17, 0), ("outcrop.snow-tor", 19, 1),
        ("deadwood.white-snags", 20, 0), ("deadwood.windthrow", 22, 0), ("deadwood.authored-winter-birch", 23, 2),
        ("rock.small", 0, 5), ("outcrop.authored-arete", 1, 4), ("deadwood.avalanche-jam", 21, 4), ("tor.moraine", 7, 6), ("relic.authored-winter-sledge", 14, 6),
        ("tree.pine-1", 16, 7), ("rock.medium", 20, 7), ("skeleton.ivory-bed", 1, 9), ("farmyard.authored-winter-cutters", 22, 9),
        ("mountain.authored-serac", 4, 10), ("tree.small", 8, 12), ("outcrop.authored-winter-icefall", 12, 11), ("tor.shale-steps", 14, 12), ("outcrop.folded-gneiss", 16, 12),
        ("tor.snow-scree", 17, 11), ("outcrop.snow-tor", 22, 11),
        ("mountain.medium", 2, 14), ("mountain.small", 15, 14), ("mountain.small", 19, 14));

    /// <summary>
    /// The south (ADR-554, ADR-758): graves and a vault by the western dwellings, blighted oaks and ruins by the eastern ones; mesas, a crater and bones on
    /// the dry side of the ridge.
    /// </summary>
    private static void Waste(MapSketch sketch) => sketch.Scenery(
        ("butte.caprock-twins", 5, 18), ("bones.small", 8, 18), ("crater.medium", 11, 18), ("butte.fortress-mesa", 14, 18), ("butte.iron-fins", 17, 18),
        ("blight.briar-maw", 22, 19), ("skeleton.wyrm-fall", 1, 20), ("ruins.small", 21, 20), ("outcrop.varnish-reef", 23, 20), ("dead-tree.twisted-3", 16, 23),
        ("skeleton.tyrannosaur", 20, 23), ("blight.wheel-tangle", 7, 24), ("farmyard.broken-cart", 14, 24), ("dead-tree.small", 0, 25), ("outcrop.authored-fang", 1, 25),
        ("ruins.medium", 21, 25), ("graveyard.broken-rails", 1, 27), ("graveyard.leaning-graves", 0, 28), ("hamlet.authored-workshop-necropolis", 10, 28),
        ("graveyard.hillside-vault", 2, 23), ("graveyard.chain-spire", 19, 28), ("blight.shroud-larch", 23, 28), ("dead-tree.twisted-1", 12, 29),
        ("dead-tree.twisted", 14, 29), ("blight.widow-oak", 22, 30));
}
