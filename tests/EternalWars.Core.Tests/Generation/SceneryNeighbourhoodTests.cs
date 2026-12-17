using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>
/// How the generator and the editor's scatter combine their pieces (ADR-555): a kind is drawn more beside its own kind and its group, so woods
/// grow as woods and rocks lie in fields, and a landmark kind is laid only a few times a fill.
/// </summary>
public class SceneryNeighbourhoodTests
{
    [Fact]
    public void SnowFavoursTreelineStandsOverOrdinaryThickets()
    {
        Assert.True(SceneryPlacer.Weight("treeline", TerrainType.Snow) > SceneryPlacer.Weight("thicket", TerrainType.Snow));
        Assert.True(SceneryPlacer.Weight("treeline", TerrainType.Snow) > SceneryPlacer.Weight("treeline", TerrainType.Highlands));
    }

    [Fact]
    public void AKind_IsDrawnMoreBesideItsOwnKind_AndItsGroup_AndNotFarAway()
    {
        var near = new SceneryNeighbourhood();
        near.Add("tree", [new MapPosition(5, 5)]);

        near.Look(new MapPosition(6, 7));
        Assert.Equal(SceneryPlacer.SameKindAffinity, near.Affinity("tree"));
        Assert.Equal(SceneryPlacer.GroupAffinity, near.Affinity("thicket"));
        Assert.Equal(1, near.Affinity("rock"));

        near.Look(new MapPosition(5, 5 + SceneryNeighbourhood.Reach + 1));
        Assert.Equal(1, near.Affinity("tree"));
        Assert.Equal("stone", SceneryPlacer.GroupOf("outcrop"));
        Assert.Equal(SceneryPlacer.GroupOf("dead-tree"), SceneryPlacer.GroupOf("skeleton"));
    }

    [Fact]
    public void ALandmarkKind_IsLaidOnlyAFewTimesAFill()
    {
        var near = new SceneryNeighbourhood();
        Assert.True(near.Allows("skeleton"));
        near.Add("skeleton", [new MapPosition(1, 1)]);
        Assert.False(near.Allows("skeleton"));

        for (var i = 0; i < SceneryPlacer.MostOf("hamlet"); i++)
        {
            Assert.True(near.Allows("hamlet"));
            near.Add("hamlet", [new MapPosition(i * 4, 9)]);
        }

        Assert.False(near.Allows("hamlet"));
        for (var i = 0; i < 50; i++)
        {
            near.Add("rock", [new MapPosition(i, 20)]);
        }

        Assert.True(near.Allows("rock"));
    }

    /// <summary>A farmyard's carts, wells and ricks (ADR-560) grow by the hamlet's buildings and are laid a few a fill, like them.</summary>
    [Fact]
    public void AFarmyard_IsDrawnMoreBesideAHamlet_AndLaidAFewTimesAFill()
    {
        var near = new SceneryNeighbourhood();
        near.Add("hamlet", [new MapPosition(5, 5)]);
        near.Look(new MapPosition(7, 6));

        Assert.Equal(SceneryPlacer.GroupAffinity, near.Affinity("farmyard"));
        for (var i = 0; i < SceneryPlacer.MostOf("farmyard"); i++)
        {
            Assert.True(near.Allows("farmyard"));
            near.Add("farmyard", [new MapPosition(i * 3, 12)]);
        }

        Assert.False(near.Allows("farmyard"));
        Assert.True(near.Allows("hamlet"));
    }

    [Fact]
    public void AGeneratedWasteland_HasAtMostOneGiantSkeletonAZone()
    {
        var template = BuiltInTemplates.Find("duel")!;
        template = template with { Zones = [.. template.Zones.Select(z => z with { Terrains = [TerrainType.Wasteland] })] };
        var map = MapGenerator.Generate(template, 96, 2);
        var skeletons = map.Objects.OfType<Scenery>().Where(s => SceneryPlacer.KindOf(s.Definition) == "skeleton").ToList();

        Assert.NotEmpty(skeletons);
        Assert.True(skeletons.Count <= template.Zones.Count * SceneryPlacer.MostOf("skeleton") * 2, $"{skeletons.Count} skeletons in {template.Zones.Count} zones");
    }

    /// <summary>
    /// A zone lays each landmark kind at most <see cref="SceneryPlacer.MostOf"/> times in its fill and as often again in its treasure's seals
    /// (ADR-560); a mirrored zone's fill is the copy of its first zone with what covers the copy's gaps and tops up its share, even where its
    /// ground differs. Before, a swamp start of Deep Roots turned its first zone's rocks and craters into 26 hamlet buildings and 16 farmyard
    /// pieces, and a zone's seals each laid a giant skeleton of their own.
    /// </summary>
    [Theory]
    [InlineData("deep-roots", 128, 1UL)]
    [InlineData("deep-roots", 128, 2UL)]
    [InlineData("deep-roots", 128, 3UL)]
    [InlineData("deep-roots", 160, 1UL)]
    [InlineData("ffa-8", 128, 1UL)]
    [InlineData("duel", 96, 1UL)]
    public void AZone_LaysEachLandmarkKind_AtMostItsCapInItsFill_AndInItsSeals(string key, int size, ulong seed)
    {
        var map = TemplateBatch.Generate(BuiltInTemplates.Find(key)!, size, seed).Generation.Map;
        var seals = map.Piles.SelectMany(p => p.Seal).ToHashSet();

        foreach (var kind in new[] { "hamlet", "farmyard", "skeleton" })
        {
            var byZone = map.Objects.OfType<Scenery>().Where(s => SceneryPlacer.KindOf(s.Definition) == kind)
                .GroupBy(s => (Zone: map.Layout.ZoneAt(s.Position.X, s.Position.Y, s.Position.Level), Seal: s.OccupiedCells().Any(c => seals.Contains(c.Position))));
            foreach (var group in byZone)
            {
                Assert.True(group.Count() <= SceneryPlacer.MostOf(kind),
                    $"{group.Count()} {kind} pieces in zone {group.Key.Zone}'s {(group.Key.Seal ? "seals" : "fill")}");
            }
        }
    }
}
