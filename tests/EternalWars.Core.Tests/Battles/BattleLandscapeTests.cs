using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Battles;

public class BattleLandscapeTests
{
    private static readonly MapPosition Location = new(7, 9);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RebuildingAfterDamageKeepsTheSameStreetAndGrove(int level)
    {
        var layout = SiegeLayout.Of(SiegeRules.Create(new SiegeSpec(level, 4, new TownTypeId(TownIds.Haven))));
        var broken = layout with { Structures = layout.Structures.Select(s => s with { Health = 0 }).ToList() };
        var original = new BattleLandscape(TerrainType.Grass, Location, BattleState.SiegeWidth, false, layout);
        var restored = new BattleLandscape(TerrainType.Grass, Location, BattleState.SiegeWidth, false, broken);

        Assert.Equal(TownIds.Haven, original.Town?.Value);
        Assert.Equal(level, original.Fort);
        Assert.Equal(original.Pattern, restored.Pattern);
        Assert.Equal(original.Ground.Raster(), restored.Ground.Raster());
        Assert.Equal(original.Surround(false), restored.Surround(false));
        foreach (var prop in original.Surround(false))
            Assert.Equal(original.Relief.HeightAt(prop.X, prop.Z), restored.Relief.HeightAt(prop.X, prop.Z));
        Assert.False(original.Fits(20, 6, 1));
        foreach (var structure in layout.Structures)
        {
            var rect = structure.Rect;
            Assert.False(original.Fits((rect.X + 0.5f) * BattleLandscape.CellSize, (rect.Y + 0.5f) * BattleLandscape.CellSize, 1));
        }
    }

    [Theory]
    [InlineData(28)]
    [InlineData(30)]
    [InlineData(34)]
    [InlineData(BattleState.SiegeWidth)]
    public void ReliefKeepsThePlayingPlaneMachinesAndStreetLevel(int columns)
    {
        var fort = columns == BattleState.SiegeWidth
            ? SiegeLayout.Of(SiegeRules.Create(new SiegeSpec(3, 5, new TownTypeId(TownIds.Haven)))) : null;
        var relief = new BattleLandscape(TerrainType.Subterranean, Location, columns, false, fort).Relief;
        Assert.Equal(384, relief.X[^1] - relief.X[0]);
        Assert.Equal(192, relief.Z[^1] - relief.Z[0]);
        Assert.InRange((relief.X.Count - 1) * (relief.Z.Count - 1) * 2, 1, 14000);
        var end = columns * BattleLandscape.CellSize + (fort is null ? 1.5f : 8);
        for (var x = -1.5f; x <= end; x += 0.25f)
        for (var z = -1f; z <= BattleState.Height * BattleLandscape.CellSize + 1; z += 0.25f)
            Assert.Equal(0, relief.HeightAt(x, z));
        if (fort is not null)
        {
            for (var x = SiegeRules.WallX * BattleLandscape.CellSize; x <= end; x += 0.5f)
                Assert.Equal(0, relief.HeightAt(x, -2.5f));
        }
        Assert.True(relief.HeightAt(1, -8) > 0.5f);
    }

    [Fact]
    public void TownArchitectureHasClearGroundBeyondBothEndsOfTheWall()
    {
        foreach (var level in new[] { 1, 2, 3 })
        {
            var layout = SiegeLayout.Of(SiegeRules.Create(new SiegeSpec(level, 4, new TownTypeId(TownIds.Sylvan))));
            var land = new BattleLandscape(TerrainType.ForestFloor, Location, BattleState.SiegeWidth, false, layout);
            var wall = SiegeRules.WallX * BattleLandscape.CellSize;
            Assert.False(land.Fits(wall + 1, -3, 1));
            Assert.False(land.Fits(wall + 1, BattleState.Height * BattleLandscape.CellSize + 3, 1));
            Assert.All(land.Surround(false), p => Assert.True(p.X + p.Size / 2 < wall));
            Assert.True(land.Surround(true).ToHashSet().IsProperSubsetOf(land.Surround(false)));
        }
    }

    [Fact]
    public void BeachKeepsTheSeaClearAndTheSkirtFollowsTheSameTriangleAsTheProps()
    {
        var beach = new BattleLandscape(TerrainType.Beach, Location, 30, false, null);
        Assert.DoesNotContain(beach.Surround(false), p => p.Z < -1 && p.X is >= 0 and <= 15);
        Assert.Equal(0, beach.Relief.HeightAt(7, -5));
        var relief = new BattleLandscape(TerrainType.Highlands, Location, 30, false, null).Relief;
        // Midpoints of the shared diagonal, including the coarser outer spans.
        for (var j = 0; j < relief.Z.Count - 1; j++)
        for (var i = 0; i < relief.X.Count - 1; i++)
        {
            var x = (relief.X[i] + relief.X[i + 1]) / 2;
            var z = (relief.Z[j] + relief.Z[j + 1]) / 2;
            Assert.Equal((relief[i + 1, j] + relief[i, j + 1]) / 2, relief.HeightAt(x, z), 5);
        }
    }

    [Fact]
    public void PlayableLitterNeverInheritsTheVergePlantsScale()
    {
        var land = new BattleLandscape(TerrainType.Grass, Location, 30, true, null);
        var props = land.Surround(false).ToArray();
        Assert.Contains(props, p => p.Fine && p.Model == land.Art.Tuft);
        Assert.Contains(props, p => !p.Fine && p.Model == land.Art.Tuft);
        foreach (var prop in props.Where(p => p.Model == land.Art.Tuft || p.Model == land.Art.Litter))
        {
            Assert.Equal(!land.Fits(prop.X, prop.Z, 0.50f), prop.Fine);
            Assert.False(prop.Casts);
        }
    }

    [Theory]
    [InlineData(TerrainType.Grass, 28)]
    [InlineData(TerrainType.ForestFloor, 30)]
    [InlineData(TerrainType.Grass, 34)]
    [InlineData(TerrainType.ForestFloor, BattleState.SiegeWidth)]
    public void PermanentCoverShapesTheSoilAndPressesOnlyLowPlantsIntoTheRanks(TerrainType terrain, int columns)
    {
        var fort = columns == BattleState.SiegeWidth
            ? SiegeLayout.Of(SiegeRules.Create(new SiegeSpec(3, 5, new TownTypeId(TownIds.Haven)))) : null;
        var rock = new BattleObstacle(1, new(8, 6), ObstacleClass.Small);
        var cliff = new BattleObstacle(2, new(14, 8), ObstacleClass.Cliff, 7);
        var land = new BattleLandscape(terrain, Location, columns, false, fort, [rock, cliff]);
        var pattern = land.Ground;
        var pixels = pattern.Raster();
        Assert.Equal(pattern.Width * pattern.Height * 3, pixels.Length);
        Assert.True(Contact(4.5f, 3.5f) > 240);
        Assert.True(Contact(7.5f, 5.75f) > 240);
        Assert.Equal(0, Contact(4.5f, 5));
        Assert.Equal(0, Contact(7.5f, 8.25f));

        var full = land.Surround(false).ToHashSet();
        Assert.True(land.Surround(true).ToHashSet().IsProperSubsetOf(full));
        Assert.Contains(full, p => p.Pressed && p.Model == land.Art.Tuft);
        foreach (var prop in full.Where(p => p.Pressed))
        {
            Assert.False(prop.Casts);
            Assert.True(prop.Fine);
            Assert.InRange(prop.Size, 0.1f, 0.38f);
            if (fort is not null)
                Assert.True(prop.X + prop.Size / 2 < (SiegeRules.WallX - SiegeRules.MoatColumns) * BattleLandscape.CellSize);
        }

        // A restored obstacle list may arrive in another order and include spell rubble and walls.
        var restored = new BattleLandscape(terrain, Location, columns, false, fort,
            [cliff, new(3, new(5, 6), ObstacleClass.Rubble), rock, new(4, new(9, 8), ObstacleClass.Wall)]);
        Assert.Equal(pixels, restored.Ground.Raster());
        Assert.Equal(land.Surround(false), restored.Surround(false));

        byte Contact(float x, float z)
        {
            const float margin = BattleGroundPattern.Margin;
            var u = (int)((x + margin) * pattern.Width / (columns * BattleLandscape.CellSize + 2 * margin));
            var v = (int)((z + margin) * pattern.Height / (BattleState.Height * BattleLandscape.CellSize + 2 * margin));
            return pixels[(v * pattern.Width + u) * 3];
        }
    }

    [Fact]
    public void SparseUsesASubsetAndAllTallPropsClearTheField()
    {
        var land = new BattleLandscape(TerrainType.Grass, Location, 30, true, null);
        var full = land.Surround(false).ToHashSet();
        var low = land.Surround(true).ToHashSet();
        Assert.NotEmpty(low);
        Assert.True(low.IsProperSubsetOf(full));
        Assert.False(land.Fits(-0.75f, 6, 1));
        Assert.False(land.Fits(15.75f, 6, 1));
        var names = SceneryArt.Default.Models.Select(m => m.Model).ToHashSet();
        foreach (var prop in full)
        {
            Assert.Contains(prop.Model, names);
            if (prop.Casts || prop.Model.StartsWith("tree_", StringComparison.Ordinal))
            {
                Assert.True(land.Fits(prop.X, prop.Z, prop.Size));
            }
        }
    }

    [Fact]
    public void DifferentFieldsVaryAndOtherTerrainDoesNotGetMeadowProps()
    {
        var field = new BattleLandscape(TerrainType.Grass, Location, 30, false, null);
        var other = new BattleLandscape(TerrainType.Grass, Location with { Level = 1 }, 30, false, null);
        var nearby = new BattleLandscape(TerrainType.Grass, Location with { X = Location.X + 1 }, 30, false, null);
        var dirt = new BattleLandscape(TerrainType.Dirt, Location, 30, false, null);
        Assert.NotEqual(field.Pattern, other.Pattern);
        var soil = field.Ground.Raster();
        Assert.NotEqual(soil, other.Ground.Raster());
        Assert.NotEqual(soil, nearby.Ground.Raster());
        Assert.NotEqual(soil, dirt.Ground.Raster());
        Assert.Null(field.Town);
        Assert.NotEmpty(dirt.Surround(false));
        Assert.DoesNotContain(dirt.Surround(false), p => p.Model == "clutter_white_clover");
    }

    [Theory]
    [InlineData(28, 7, 9)]
    [InlineData(30, 1, 13)]
    [InlineData(34, 9, 0)]
    [InlineData(BattleState.SiegeWidth, 3, 8)]
    public void EveryPassableGroundHasDistinctCataloguedArtAtBothDensities(int columns, int x, int y)
    {
        var names = SceneryArt.Default.Models.Select(m => m.Model).Concat(SceneryVariants.All.Select(v => v.Model)).ToHashSet();
        var recipes = new HashSet<BattleBiome>();
        var fort = columns == BattleState.SiegeWidth
            ? SiegeLayout.Of(SiegeRules.Create(new SiegeSpec(3, 5, new TownTypeId(TownIds.Haven)))) : null;
        foreach (var terrain in Enum.GetValues<TerrainType>().Where(TerrainCatalog.Default.IsPassable))
        {
            var land = new BattleLandscape(terrain, new MapPosition(x, y), columns, false, fort);
            Assert.Equal(terrain, land.Terrain);
            Assert.True(recipes.Add(land.Art));
            Assert.Contains(land.Art.Small, names);
            Assert.Contains(land.Art.Big, names);
            var full = land.Surround(false).ToHashSet();
            var sparse = land.Surround(true).ToHashSet();
            Assert.NotEmpty(sparse);
            if (terrain is TerrainType.Snow or TerrainType.Ice)
                Assert.DoesNotContain(full, p => p.Pressed);
            else
                Assert.Contains(sparse, p => p.Pressed);
            Assert.True(sparse.IsProperSubsetOf(full));
            foreach (var prop in full)
            {
                Assert.Contains(prop.Model, names);
                if (prop.Pressed)
                {
                    Assert.False(prop.Casts);
                    Assert.True(prop.Size < BattleLandscape.CellSize);
                }
                else
                {
                    Assert.True(land.Fits(prop.X, prop.Z, prop.Size));
                }

                if (terrain == TerrainType.Beach && (prop.Model == land.Art.Tuft || prop.Model == land.Art.Litter))
                    Assert.True(prop.Z - prop.Size / 2 >= -1, $"Beach ground cover reaches open water at {prop}");
                if (fort is not null && prop.Z + prop.Size / 2 > 0 && prop.Z - prop.Size / 2 < BattleState.Height * BattleLandscape.CellSize)
                    Assert.True(prop.X + prop.Size / 2 < (SiegeRules.WallX - SiegeRules.MoatColumns) * BattleLandscape.CellSize,
                        $"{terrain} scenery reaches the moat at {prop}");
            }
        }

        Assert.Equal(TerrainType.ShallowWater, BattleBiome.Surface(TerrainType.Water));
        Assert.Equal(TerrainType.RockyGround, BattleBiome.Surface(TerrainType.Rock));
    }

    [Fact]
    public void LandmarksStayVisibleOnLowAndTheOtherFlankYieldsToTheTown()
    {
        var fort = SiegeLayout.Of(SiegeRules.Create(new SiegeSpec(3, 5, new TownTypeId(TownIds.Haven))));
        foreach (var terrain in Enum.GetValues<TerrainType>().Where(TerrainCatalog.Default.IsPassable))
        {
            if (terrain is TerrainType.Grass or TerrainType.ForestFloor) continue;
            var field = new BattleLandscape(terrain, Location, 30, false, null);
            var siege = new BattleLandscape(terrain, Location, BattleState.SiegeWidth, false, fort);
            foreach (var land in new[] { field, siege })
            {
                var sparse = land.Surround(true).ToHashSet();
                var full = land.Surround(false).ToArray();
                var landmark = Assert.Single(full, p => p.Model == land.Art.Landmark);
                Assert.Contains(landmark, sparse);
                Assert.InRange(landmark.X, -4f, -3f);
                Assert.InRange(landmark.Z, 4f, 8f);
                Assert.DoesNotContain(full, p => p != landmark && p.Size > 2 &&
                    Math.Abs(p.X - landmark.X) < 2 && Math.Abs(p.Z - landmark.Z) < 2);
                if (land.Fort > 0)
                {
                    Assert.DoesNotContain(full, p => p.Model == land.Art.Flank);
                    continue;
                }

                var flank = Assert.Single(full, p => p.Model == land.Art.Flank);
                Assert.Contains(flank, sparse);
                Assert.True(flank.X > 30 * BattleLandscape.CellSize);
                Assert.True(Math.Abs(flank.Z - landmark.Z) > 2);
            }
        }
    }

    [Fact]
    public void EveryTownKeepsItsOwnIdentityOnForeignGroundAndReservesTheStreet()
    {
        var towns = BuiltInMapObjects.PlayableTowns.Select(t => t.Value).Append(TownIds.Conflux).Append(TownIds.DragonUtopia);
        foreach (var town in towns)
        {
            var layout = SiegeLayout.Of(SiegeRules.Create(new SiegeSpec(3, 5, new TownTypeId(town))));
            var land = new BattleLandscape(TerrainType.Snow, Location, BattleState.SiegeWidth, false, layout);
            Assert.Equal(town, land.Town?.Value);
            Assert.Equal(TerrainType.Snow, land.Terrain);
            Assert.Equal(SiegeRules.WallX, land.BrightColumns);
            Assert.False(land.Fits(19.5f, 6, 2));
            Assert.Contains(town, RegionalArchitecture.Styles(BuiltInMapObjects.Dwelling));
            Assert.DoesNotContain(land.Surround(false), p => p.X >= 18 && p.Z is >= 0 and <= 12);
        }
    }

    [Theory]
    [InlineData(TerrainType.Snow, 34)]
    [InlineData(TerrainType.Ice, 34)]
    [InlineData(TerrainType.Rough, 34)]
    [InlineData(TerrainType.Lava, 0)]
    public void GridContrastReachesTheFinalColumnOnOpenGround(TerrainType terrain, int bright)
    {
        var land = new BattleLandscape(terrain, Location, 34, false, null);
        Assert.Equal(bright, land.BrightColumns);
    }

    [Fact]
    public void CliffSegmentsEndAtTheLastBlockedCellEvenForOddLengths()
    {
        for (var rows = 6; rows <= 12; rows++)
        {
            var end = 0f;
            foreach (var (center, length) in BattleLandscape.CliffSpans(rows))
            {
                Assert.Equal(end, center - (length / 2));
                end = center + (length / 2);
            }

            Assert.Equal(rows * BattleLandscape.CellSize, end);
        }
    }
}
