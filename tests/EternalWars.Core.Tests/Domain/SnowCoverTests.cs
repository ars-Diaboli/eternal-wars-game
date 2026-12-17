using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class SnowCoverTests
{
    [Theory]
    [InlineData("town.haven", true)]
    [InlineData("mine.gold", true)]
    [InlineData("mine.abandoned.lumber", true)]
    [InlineData("deposit.crystal", true)]
    [InlineData("obelisk", true)]
    [InlineData("scenery.rock.small", true)]
    [InlineData("scenery.pond.small", false)]
    [InlineData("loot.warriors-tomb", true)]
    [InlineData("loot.corpse", true)]
    [InlineData("loot.campfire", false)]
    [InlineData("loot.mages-chest", false)]
    [InlineData("pile.gold", false)]
    [InlineData("chest", false)]
    [InlineData("artifact.minor", false)]
    [InlineData("pandoras-box", false)]
    [InlineData("monster", false)]
    public void OnlyFixedObjectsCatchSnow(string id, bool expected)
    {
        var site = MapObjectCatalog.Default.Get(id);
        var map = new AdventureMap(10, 10, fill: TerrainType.Snow);
        Assert.Equal(expected, SnowCover.Applies(map, site, new MapPosition(1, 1), site.Footprint));
    }

    [Fact]
    public void AWintryApproachDoesNotBreakATieUnderTheMine()
    {
        var map = TestWorld.Create("...", "...", "...").Map;
        var site = MapObjectCatalog.Default.Get("mine.ore");
        bool Covered() => SnowCover.Applies(map, site, new MapPosition(0, 0), site.Footprint);
        map.SetTerrain(new MapPosition(1, 2), TerrainType.Snow);
        for (var x = 0; x < 3; x++)
        {
            map.SetTerrain(new MapPosition(x, 0), TerrainType.Ice);
        }

        Assert.False(Covered());
        map.SetTerrain(new MapPosition(0, 1), TerrainType.Snow);
        Assert.True(Covered());
    }
}
