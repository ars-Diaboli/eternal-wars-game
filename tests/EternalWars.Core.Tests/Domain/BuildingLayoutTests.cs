using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class BuildingLayoutTests
{
    [Theory]
    [InlineData("bank.crypt", 2.92f, 1.85f)]
    [InlineData("bank.dragon-city", 2.91f, 2.32f)]
    [InlineData("warehouse.ore", 2.9f, 1.91f)]
    [InlineData("provider.windmill", 1.92f, 1.99f)]
    [InlineData("buff.mana-vortex", .9f, 1.87f)]
    [InlineData("prison", .97f, .97f)]
    [InlineData("obelisk", .92f, .92f)]
    public void EarlierWalkInLayoutsReserveTheWholeRiderTile(string id, float width, float depth)
    {
        var current = BuiltInMapObjects.All.Single(s => s.Id == id);
        Assert.True(current.Footprint.IsAdjacent);
        var old = BuiltInMapObjects.Legacy(current);
        Assert.True(BuildingLayout.Applies(old));
        var fp = old.Footprint;
        var (x, z) = fp.VisitOffset;
        foreach (var turn in new[] { -BuildingLayout.MaxDegrees, 0, BuildingLayout.MaxDegrees })
        {
            var fit = BuildingLayout.Fit(old, width, depth, turn);
            Assert.Equal(0f, fit.Degrees);
            var right = (fp.Width + width * fit.Scale * fit.StretchX) / 2 + fit.OffsetX;
            var front = (fp.Height + depth * fit.Scale * fit.StretchZ) / 2 + fit.OffsetZ;
            Assert.True(right <= x + .0001f || front <= z + .0001f);
        }
    }

    [Fact]
    public void WarehouseKeepsAllThreeRearBaysAndTheOpenCorner()
    {
        var store = BuiltInMapObjects.All.First(s => s.Id == "warehouse.ore");
        Assert.Equal(new BuildingLayout(0, 1, 0), BuildingLayout.Fit(store, 2.91f, 1.93f, 15));
    }
}
