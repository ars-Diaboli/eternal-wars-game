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
}
