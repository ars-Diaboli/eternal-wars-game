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
/// The third shipped arena map (ADR-180, ADR-758): <b>Four Banners</b>, 41 × 24, two teams of two (Blue and Green in the west, Red and Yellow in
/// the east), each player with a random town and hero of its faction. Allies share their half and may trade troops; each side's strongest hero
/// fights. Each half has its own combat place: the first player in turn order with a hero standing on one defends there. The halves mirror each
/// other in ground, sites and the cells the scenery takes, while each quarter has a landmark of its own.
/// </summary>
public static class FourBannersScenario
{
    public const string Name = "Four Banners";

    /// <summary>The west half; the east half is its mirror image.</summary>
    private static readonly string[] West =
    [
        "hhggggggffgggggh##",
        "hgggggggffgggghhhh",
        "gggggggggggggghhhh",
        "ggggggggggggggghhh",
        "ggggggggggggggggrr",
        "ggggggggggggggggrr",
        "gggggggggggggggggr",
        "gggggggggggggggggg",
        "ggggggggggggggggg#",
        "gggggggggdddggggg#",
        "ggggggggdddddddggg",
        "gggggggddddddddggg",
        "ffggggggdddddddgg#",
        "ffgggggggdddggggg#",
        "fggggggggggggggggr",
        "ggggggggggggggggrr",
        "gggggggggggggggggr",
        "gggggggggggggggggg",
        "gggggggggggggggggg",
        "gggggggggggggggggg",
        "gggggggggggggggggg",
        "gggggggggggggggggr",
        "fggggggggggggggggr",
        "ffgggggggggggggggr",
    ];

    /// <summary>The wall between the halves, five tiles so that a hero cannot see across it (ADR-199), with three hollows closed in by rock for its peaks.</summary>
    private static readonly string[] Wall = [.. Enumerable.Range(0, 24).Select(y => y is (>= 2 and <= 4) or (>= 10 and <= 12) or (>= 18 and <= 20) ? "#kkk#" : "#####")];

    public static GameState Create(ContentCatalogs? content = null)
    {
        var sketch = new MapSketch(
            content ?? ContentCatalogs.Default,
            Name,
            "Arena, two against two. Blue and Green hold the west, Red and Yellow the east, each with a realm of its choosing. Allies share their land and may hand each other troops; on the second day each side's strongest hero fights. Stand on your side's combat place to defend on your own ground.",
            MapSketch.MirroredX(West, Wall));
        var west = new TeamId(0);
        var east = new TeamId(1);
        var players = new[]
        {
            new Player(new PlayerId(0), "Blue", isHuman: true, west),
            new Player(new PlayerId(1), "Red", isHuman: false, east),
            new Player(new PlayerId(2), "Green", isHuman: false, west),
            new Player(new PlayerId(3), "Yellow", isHuman: false, east),
        };
        var heroes = new List<Hero>();

        Half(players[0].Id, players[2].Id, "Northwatch", "Southwatch", 1);
        sketch.Mirror = MirrorAxis.X;
        Half(players[1].Id, players[3].Id, "Dawnspire", "Duskspire", 2);

        // Scenery after both halves' sites, so that adding a piece moves no site's number.
        sketch.Mirror = MirrorAxis.None;
        Common(sketch);
        WestQuarters(sketch);
        sketch.Mirror = MirrorAxis.X;
        Common(sketch);
        EastQuarters(sketch);
        sketch.Mirror = MirrorAxis.None;
        sketch.Scenery(("mountain.authored-granite", 19, 2), ("mountain.authored-talus", 19, 10), ("mountain.authored-granite", 19, 18));
        return sketch.BuildArena(players, heroes);

        static Army StartingArmy() => Army.Of(new(BuiltInCreatures.Wolf, 20), new("neutral.bandit", 5));

        void Half(PlayerId north, PlayerId south, string northTown, string southTown, int firstHero)
        {
            // Each ally's start zone is its quarter of the half; allies' zones may touch (ADR-199).
            sketch.StartZone(north, 0, 0, West[0].Length, West.Length / 2);
            sketch.StartZone(south, 0, West.Length / 2, West[0].Length, West.Length / 2);
            sketch.AddTown(null, 1, 1, north, northTown);
            heroes.Add(sketch.AddRandomHero(firstHero, north, 4, 8, StartingArmy()));
            sketch.AddTown(null, 1, 15, south, southTown);
            heroes.Add(sketch.AddRandomHero(firstHero + 2, south, 4, 22, StartingArmy()));
            sketch.Place(BuiltInMapObjects.CombatPlace, 12, 11);

            sketch.Pile(ResourceType.Gold, 10, 2, 2500);
            sketch.Pile(ResourceType.Gold, 10, 21, 2500);
            sketch.Pile(ResourceType.Lumber, 16, 7, 10);
            sketch.Pile(ResourceType.Ore, 16, 16, 10);
            sketch.Place(BuiltInMapObjects.TreasureChest, 14, 2);
            sketch.Place(BuiltInMapObjects.TreasureChest, 14, 21);
            sketch.Box(9, 7, new BoxContents { Attack = 1, Defense = 1, SpellPower = 1, Knowledge = 1 }, new CreatureStack(BuiltInCreatures.Wolf, 25));
            sketch.Box(9, 16, new BoxContents { Creatures = [new CreatureStack("neutral.troll", 6)] }, new CreatureStack("neutral.bandit", 15));
            sketch.WitchHut(12, 4, BuiltInSkills.Leadership, BuiltInSkills.Logistics);
            sketch.WitchHut(12, 18, BuiltInSkills.Archery, BuiltInSkills.Armor);
            sketch.Place(BuiltInMapObjects.ShrineId(2), 15, 9);
            sketch.Place(BuiltInMapObjects.ShrineId(1), 15, 13);
            sketch.Place(BuiltInMapObjects.Arena, 6, 10);
            sketch.Place(BuiltInMapObjects.Temple, 2, 10);
            sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 8, 4);
            sketch.Monster("neutral.troll", 8, 16, 23);
            sketch.Place(BuiltInMapObjects.ArtifactId(ArtifactTier.Major), 17, 23);
        }
    }

    /// <summary>What both halves share (ADR-554): woods along the edges, a pond, and the rock that has come off the wall.</summary>
    private static void Common(MapSketch sketch) => sketch.Scenery(
        ("tree.grove", 8, 0), ("tree.small", 10, 0), ("tree.small", 0, 0), ("tree.grove", 0, 12), ("bush.row", 0, 14), ("tree.pine-2", 11, 23), ("tree.pine-1", 7, 23),
        ("tree.pair", 0, 23), ("tree.pair", 12, 21), ("pond.small", 16, 17), ("farmyard.broken-cart", 9, 13),
        ("rock.medium", 16, 4), ("outcrop.karst-needles", 17, 6), ("outcrop.split-quartzite", 17, 14), ("rock.small", 17, 21));

    /// <summary>
    /// Northwatch's broken keep among orchards and Southwatch's ancestor stones by the dyers' yard. <see cref="EastQuarters"/> has a piece of the same
    /// shape for each, so that the scenery closes the same tiles in both halves.
    /// </summary>
    private static void WestQuarters(MapSketch sketch) => sketch.Scenery(
        ("ruins.authored-donjon", 15, 1), ("farmyard.harvest-orchard", 11, 0), ("farmyard.harvest-hay-tools", 0, 9), ("farmyard.harvest-stooks", 6, 9),
        ("deadwood.authored-woodlot-ivy", 14, 6), ("relic.old-millstone", 9, 5), ("bush.small", 10, 6), ("outcrop.ivy-crag", 11, 5), ("farmyard.hay-hurdle", 1, 8),
        ("relic.authored-ancestors", 4, 13), ("hamlet.dyer-cottage", 15, 18), ("flowers.bed", 9, 14), ("relic.authored-verge-milestone", 12, 16));

    /// <summary>Dawnspire's fallen hall by a coppiced wood and Duskspire's owl stone by the reed farm, piece for piece the shapes of <see cref="WestQuarters"/>.</summary>
    private static void EastQuarters(MapSketch sketch) => sketch.Scenery(
        ("ruins.authored-hall", 15, 1), ("thicket.authored-woodlot-glade", 11, 0), ("farmyard.skep-shelter", 0, 9), ("farmyard.harvest-plough", 6, 9),
        ("deadwood.authored-woodlot-arch", 14, 6), ("relic.ivy-column", 9, 5), ("flowers.small", 10, 6), ("outcrop.fern-ledge", 11, 5), ("farmyard.authored-verge-trough", 1, 8),
        ("relic.authored-owl", 4, 13), ("hamlet.reed-farmstead", 15, 18), ("farmyard.harvest-sunflowers", 9, 14), ("farmyard.authored-verge-wheel", 12, 16));
}
