using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using Xunit;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Which ground family a piece of scenery is drawn in, and which family stands in for one not drawn (ADR-429).</summary>
public class SceneryFamiliesTests
{
    private static MapObjectDefinition Piece(string id, params string[] rows) => new(id, "Rock", MapObjectKind.Scenery, Footprint.Obstacle(rows));

    [Fact]
    public void ScreeAndLandmarksKeepSeparateFinishesAndFootprints()
    {
        string[] names = ["obstacle_obsidian_scree", "obstacle_river_shingle",
            "scenery_landmark_sulphur_throat", "scenery_landmark_broken_caldera", "scenery_landmark_ochre_erratic_field"];
        var finishes = names.Select(name => Assert.IsType<ScreeArt>(ScreeArt.For(name))).ToList();
        Assert.Equal(ScreeArt.Shared, Assert.Single(finishes.Select(v => v.Mesh).Distinct()));
        Assert.Equal(names.Length, finishes.Select(v => v.Texture).Distinct().Count());
        Assert.Equal(names.Length, finishes.Select(v => v.Degrees).Distinct().Count());
        foreach (var name in names.Skip(2))
        {
            var footprint = SceneryVariants.All.Single(v => v.Model == name).Definition.Footprint;
            var art = ScreeArt.For(name)!;
            Assert.Equal((float)footprint.Width, art.Width);
            Assert.InRange(art.Depth, footprint.Height - 0.1f, (float)footprint.Height);
        }
    }

    [Theory]
    [InlineData("small", 7)]
    [InlineData("medium", 6)]
    [InlineData("large", 6)]
    [InlineData("huge", 5)]
    public void RockFamiliesShareOneMeshPerSize(string size, int count)
    {
        var variants = SceneryFamilies.All.Select(f => RockArt.For($"scenery_rock_{size}_{f}")).OfType<RockArt>().ToArray();
        Assert.Equal(count, variants.Length);
        Assert.Equal($"scenery_rock_{size}_rock", Assert.Single(variants.Select(v => v.Mesh).Distinct()));
        Assert.Equal(count, variants.Select(v => v.Texture).Distinct().Count());
        if (size == "huge")
        {
            Assert.All(variants, v => Assert.Equal(0, v.Degrees));
            Assert.Contains(variants, v => v.Mirror);
        }
        else
        {
            Assert.Equal(count, variants.Select(v => v.Degrees).Distinct().Count());
            Assert.All(SceneryVariants.All.Where(v => v.Model.StartsWith($"scenery_rock_{size}_", StringComparison.Ordinal)),
                v => Assert.NotNull(RockArt.For(v.Model)));
        }
    }

    [Fact]
    public void EveryGround_HasAFamily_AsThePromptsGroupThem()
    {
        Assert.Equal(SceneryFamilies.Green, SceneryFamilies.Of(TerrainType.ForestFloor));
        Assert.Equal(SceneryFamilies.Cold, SceneryFamilies.Of(TerrainType.Ice));
        Assert.Equal(SceneryFamilies.Dry, SceneryFamilies.Of(TerrainType.Beach));
        Assert.Equal(SceneryFamilies.Wet, SceneryFamilies.Of(TerrainType.ShallowWater));
        Assert.Equal(SceneryFamilies.Dead, SceneryFamilies.Of(TerrainType.CursedLands));
        Assert.Equal(SceneryFamilies.Fire, SceneryFamilies.Of(TerrainType.Lava));
        Assert.Equal(SceneryFamilies.Deep, SceneryFamilies.Of(TerrainType.Subterranean));
        Assert.Equal(SceneryFamilies.Rock, SceneryFamilies.Of(TerrainType.RockyGround));
        Assert.All(Enum.GetValues<TerrainType>(), t => Assert.Contains(SceneryFamilies.Of(t), SceneryFamilies.All));
    }

    [Fact]
    public void APiece_TakesTheFamilyOfMostOfItsBlockedCells_NotItsFreeOnes()
    {
        var map = new AdventureMap(4, 4);
        map.SetTerrain(new MapPosition(1, 0, 0), TerrainType.Snow);
        map.SetTerrain(new MapPosition(1, 1, 0), TerrainType.Snow);
        map.SetTerrain(new MapPosition(0, 1, 0), TerrainType.Lava);
        var crag = Piece("scenery.rock.huge", "BB", ".B");
        Assert.Equal(SceneryFamilies.Cold, SceneryFamilies.Of(map, new MapPosition(0, 0, 0), crag.Footprint));
    }

    [Fact]
    public void APieceHalfOffTheMap_CountsOnlyItsCellsOnIt()
    {
        var map = new AdventureMap(2, 2, fill: TerrainType.Sand);
        Assert.Equal(SceneryFamilies.Dry, SceneryFamilies.Of(map, new MapPosition(1, 1, 0), Footprint.Obstacle(["BB", "BB"])));
    }

    [Fact]
    public void TheOrder_StartsWithTheFamily_ThenItsNearest_AndHoldsEveryFamilyOnce()
    {
        var order = SceneryFamilies.Order(SceneryFamilies.Fire);
        Assert.Equal([SceneryFamilies.Fire, SceneryFamilies.Dry, SceneryFamilies.Rock, SceneryFamilies.Dead], order.Take(4));
        foreach (var family in SceneryFamilies.All)
        {
            Assert.Equal(SceneryFamilies.All.OrderBy(f => f), SceneryFamilies.Order(family).OrderBy(f => f));
        }
    }

    [Fact]
    public void TheModelName_IsTheRowsIdWithItsFamily()
    {
        Assert.Equal("scenery_rock_small_cold", SceneryFamilies.ModelName(Piece("scenery.rock.small", "B"), SceneryFamilies.Cold));
        Assert.Equal("scenery_dead-tree_pair_wet", SceneryFamilies.ModelName(Piece("scenery.dead-tree.pair", "BB"), SceneryFamilies.Wet));
    }
}
