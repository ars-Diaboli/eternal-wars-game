using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class FittedObjectRegionsTests
{
    [Theory]
    [InlineData(MapObjectKind.Artifact, 16)]
    [InlineData(MapObjectKind.Dwelling, 16)]
    [InlineData(MapObjectKind.Deposit, 16)]
    [InlineData(MapObjectKind.TownGate, 16)]
    [InlineData(MapObjectKind.ResourceProvider, 16)]
    [InlineData(MapObjectKind.Loot, 16)]
    [InlineData(MapObjectKind.Mine, 32)]
    [InlineData(MapObjectKind.Town, 32)]
    [InlineData(MapObjectKind.Monster, 32)]
    [InlineData(MapObjectKind.Scenery, 32)]
    [InlineData(MapObjectKind.ResourcePile, 8)]
    [InlineData(MapObjectKind.TreasureChest, 8)]
    public void FittedRegionsRespectObjectKind(MapObjectKind kind, int expected) =>
        Assert.Equal(expected, FittedObjectRegions.Tiles(kind));
}
