using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Scenarios;

/// <summary>
/// What the reworked shipped maps promise (ADR-758): a matching set of sites for each side of the two adventure maps, about as far away, with a
/// bridge on the road; arenas whose scenery makes no way from a start longer; and no fairness warning in the editor.
/// </summary>
public class ShippedMapLayoutTests
{
    private static GameState Create(string name) => name switch
    {
        "Ember March" => EmberMarchScenario.Create(),
        "Two Towns" => TownsScenario.Create(),
        "Frostfang Pass" => FrostfangPassScenario.Create(),
        _ => FourBannersScenario.Create(),
    };

    /// <summary>
    /// In the arenas each start reaches its own half only. On the two adventure maps a hero is anywhere within three days, so there the numbers count
    /// the whole map for both and <see cref="BothSides_WalkAboutAsFar_ToTheirOwnSites"/> says more.
    /// </summary>
    [Theory]
    [InlineData("Ember March")]
    [InlineData("Two Towns")]
    [InlineData("Frostfang Pass")]
    [InlineData("Four Banners")]
    public void EveryStart_HasTheSameTreasureAndGuards_WithoutAFairnessWarning(string name)
    {
        var fairness = new MapAnalysis(Create(name)).Fairness();

        Assert.Empty(fairness.Warnings);
        Assert.Single(fairness.Starts.Select(s => (s.TreasureWithin3, s.TreasureWithin7, s.GuardsWithin3, s.GuardsWithin7)).Distinct());
    }

    [Theory]
    [InlineData("Ember March")]
    [InlineData("Two Towns")]
    public void BothSides_HaveAMatchingSetOfSites(string name)
    {
        var (west, east) = Sides(Create(name), name);

        Assert.NotEmpty(west);
        Assert.Equal(west.Select(Use).Order(), east.Select(Use).Order());
    }

    /// <summary>
    /// The first hero of each side to its own sites (a signpost gives nothing), the nearest of a use against the other side's nearest of it, with the monsters out of the way. The
    /// limit is how many times longer one way may be: Two Towns is close to a mirror, Ember March's sides are built differently.
    /// </summary>
    [Theory]
    [InlineData("Ember March", 1.8)]
    [InlineData("Two Towns", 1.3)]
    public void BothSides_WalkAboutAsFar_ToTheirOwnSites(string name, double limit)
    {
        var state = Create(name);
        foreach (var monster in state.ObjectsOf<MonsterGuard>().ToList())
        {
            state.RemoveObject(monster);
        }

        var finder = new PathFinder(state);
        var (west, east) = Sides(state, name);
        var (own, other) = (Ways(state.Heroes[0], west), Ways(state.Heroes[1], east));

        Assert.NotEmpty(own);
        foreach (var ((use, near), (_, far)) in own.Zip(other))
        {
            Assert.True(Math.Max(near, far) <= limit * Math.Min(near, far), $"{use}: {near} in the west, {far} in the east");
        }

        List<(string Use, int Cost)> Ways(Hero hero, List<MapObject> sites) =>
            [.. sites.Where(s => s is not SignPost).Select(s => (Use(s), finder.FindPath(hero.Id, s.VisitPosition, respectFog: false)!.TotalCost)).Order()];
    }

    [Theory]
    [InlineData("Ember March")]
    [InlineData("Two Towns")]
    public void TheRoad_CrossesTheRiverOnABridge(string name)
    {
        var map = Create(name).Map;

        Assert.Single(map.Positions(0), p => BridgeSites.Selected(map, p));
    }

    [Theory]
    [InlineData("Frostfang Pass")]
    [InlineData("Four Banners")]
    public void TheArenasScenery_MakesNoWayFromAStartLonger(string name)
    {
        var dressed = Create(name);
        var open = Create(name);
        foreach (var piece in open.ObjectsOf<Scenery>().ToList())
        {
            open.RemoveObject(piece);
        }

        foreach (var monster in dressed.ObjectsOf<MonsterGuard>().ToList())
        {
            dressed.RemoveObject(monster);
            open.RemoveObject(open.Objects.Single(o => o.Id == monster.Id));
        }

        var (before, after) = (new PathFinder(open), new PathFinder(dressed));
        foreach (var hero in dressed.Heroes)
        foreach (var site in dressed.Objects.Where(o => o.Footprint.HasVisit))
        {
            var (bare, full) = (Cost(before), Cost(after));
            Assert.True(bare == full, $"hero {hero.Id.Value} to {site.Definition.Name} at {site.VisitPosition}: {bare} without the scenery, {full} with it");

            int? Cost(PathFinder finder) => finder.FindPath(hero.Id, site.VisitPosition, respectFog: false)?.TotalCost;
        }
    }

    /// <summary>Cursed ground is cheap for Red's Necropolis hero only, so it may lie beside the hero's ways but not shorten one.</summary>
    [Fact]
    public void FrostfangPass_CursedGround_ShortensNoWayFromRedsStart()
    {
        var cursed = FrostfangPassScenario.Create();
        var plain = FrostfangPassScenario.Create();
        var patches = plain.Map.Positions(0).Where(p => plain.Map.GetTerrain(p) == TerrainType.CursedLands).ToList();
        Assert.NotEmpty(patches);
        patches.ForEach(p => plain.Map.SetTerrain(p, TerrainType.Wasteland));
        foreach (var monster in cursed.ObjectsOf<MonsterGuard>().ToList())
        {
            cursed.RemoveObject(monster);
            plain.RemoveObject(plain.Objects.Single(o => o.Id == monster.Id));
        }

        var red = cursed.Heroes[1];
        var (with, without) = (new PathFinder(cursed), new PathFinder(plain));
        var ways = cursed.Objects.Where(o => o.Footprint.HasVisit)
            .Select(o => (Site: o, Path: with.FindPath(red.Id, o.VisitPosition, respectFog: false)))
            .Where(w => w.Path is not null)
            .ToList();

        Assert.NotEmpty(ways);
        Assert.All(ways, w => Assert.Equal(without.FindPath(red.Id, w.Site.VisitPosition, respectFog: false)!.TotalCost, w.Path!.TotalCost));
    }

    [Fact]
    public void FourBanners_MirrorsItsGroundAndTheCellsOfItsScenery()
    {
        var map = FourBannersScenario.Create();
        var last = map.Map.Width - 1;
        MapPosition Opposite(MapPosition p) => new(last - p.X, p.Y);

        Assert.All(map.Map.Positions(0), p => Assert.Equal(map.Map.GetTerrain(p), map.Map.GetTerrain(Opposite(p))));
        var wall = last / 2;
        var cells = map.ObjectsOf<Scenery>().SelectMany(s => s.OccupiedCells()).Select(c => c.Position).Where(p => Math.Abs(p.X - wall) > 2).ToHashSet();
        Assert.NotEmpty(cells);
        Assert.All(cells, p => Assert.Contains(Opposite(p), cells));
    }

    [Fact]
    public void FrostfangPass_MirrorsItsRock()
    {
        var map = FrostfangPassScenario.Create().Map;
        var middle = map.Height / 2;

        Assert.All(
            map.Positions(0).Where(p => Math.Abs(p.Y - middle) > 1),
            p => Assert.Equal(map.GetTerrain(p) == TerrainType.Rock, map.GetTerrain(new MapPosition(p.X, map.Height - 1 - p.Y)) == TerrainType.Rock));
    }

    /// <summary>The hollows in the wall, where the mountains stand, are for the eye: no hero gets in, so none can cross or look across.</summary>
    [Theory]
    [InlineData("Frostfang Pass")]
    [InlineData("Four Banners")]
    public void NoHero_GetsIntoTheWallBetweenTheHalves(string name)
    {
        var state = Create(name);
        foreach (var thing in state.Objects.Where(o => o is Scenery or MonsterGuard).ToList())
        {
            state.RemoveObject(thing);
        }

        var across = name == FourBannersScenario.Name;
        var middle = (across ? state.Map.Width : state.Map.Height) / 2;
        var hollows = state.Map.Positions(0)
            .Where(p => Math.Abs((across ? p.X : p.Y) - middle) <= 2 && state.Map.GetTerrain(p) != TerrainType.Rock)
            .ToList();
        Assert.NotEmpty(hollows);
        var finder = new PathFinder(state);
        foreach (var hero in state.Heroes)
        {
            Assert.All(hollows, p => Assert.Null(finder.FindPath(hero.Id, p, respectFog: false)));
        }
    }

    /// <summary>
    /// What stands on a map for both sides, by its place, so that a second one on one side only still counts: the finds by the middle, and on Ember
    /// March the witch hut and the sphinx, one on each side.
    /// </summary>
    private static (string Id, int X, int Y)[] Shared(string name) => name == TownsScenario.Name
        ? [(BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 16, 5), (BuiltInMapObjects.WarriorsTomb, 15, 20)]
        : [(BuiltInMapObjects.ArtifactId(ArtifactTier.Major), 17, 4), (BuiltInMapObjects.WitchHut, 13, 12), (BuiltInMapObjects.Sphinx, 21, 17)];

    /// <summary>The visitable things west and east of the middle, without the monsters, the neutral town and what stands there for both.</summary>
    private static (List<MapObject> West, List<MapObject> East) Sides(GameState state, string name)
    {
        var shared = Shared(name).Select(s => state.Objects.Single(o => (o.Definition.Id, o.Position.X, o.Position.Y) == s)).ToHashSet();
        var middle = (state.Map.Width - 1) / 2f;
        var sites = state.Objects.Where(o => o is not (Scenery or MonsterGuard or Town { Owner: null }) && !shared.Contains(o)).ToList();
        return ([.. sites.Where(o => o.VisitPosition.X < middle)], [.. sites.Where(o => o.VisitPosition.X > middle)]);
    }

    /// <summary>What a site is for: the two sides' own kinds of the same thing count as one.</summary>
    private static string Use(MapObject thing) => thing switch
    {
        Town => "town",
        Mine { Resource: ResourceType.Lumber or ResourceType.Ore } => "wood or ore mine",
        Mine { Resource: ResourceType.Gold } => "gold mine",
        Mine => "rare mine",
        ResourcePile => "pile",
        CreatureDwelling => "dwelling",
        _ when thing.Definition.Id.StartsWith("provider.", StringComparison.Ordinal) => "provider",
        _ when thing.Definition.Id.StartsWith("buff.", StringComparison.Ordinal) => "buff",
        _ => thing.Definition.Id,
    };
}
