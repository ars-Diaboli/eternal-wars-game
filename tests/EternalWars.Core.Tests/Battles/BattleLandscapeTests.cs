using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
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

        Assert.True(original.Haven);
        Assert.Equal(level, original.Fort);
        Assert.Equal(original.Pattern, restored.Pattern);
        Assert.Equal(original.Surround(false), restored.Surround(false));
        Assert.False(original.Fits(20, 6, 1));
        foreach (var structure in layout.Structures)
        {
            var rect = structure.Rect;
            Assert.False(original.Fits((rect.X + 0.5f) * BattleLandscape.CellSize, (rect.Y + 0.5f) * BattleLandscape.CellSize, 1));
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
        var dirt = new BattleLandscape(TerrainType.Dirt, Location, 30, false, null);
        Assert.NotEqual(field.Pattern, other.Pattern);
        Assert.False(field.Haven);
        Assert.Empty(dirt.Surround(false));
    }
}
