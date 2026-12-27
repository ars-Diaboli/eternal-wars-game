using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class SceneryContactTests
{
    [Fact]
    public void OnlyColdGroundBanksSnowAndLavaStaysBare()
    {
        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            var finish = SceneryContact.On(terrain);
            Assert.InRange(finish.Moss, 0f, 1f);
            Assert.InRange(finish.Sediment, 0f, 1f);
            Assert.InRange(finish.Dampness, 0f, 1f);
            Assert.InRange(finish.Snow, 0f, 1f);
            Assert.Equal(terrain is TerrainType.Ice or TerrainType.Snow, finish.Snow > 0);
            Assert.Equal(terrain == TerrainType.Lava, finish == default);
        }
    }

    [Fact]
    public void SandStaysDryWhileBanksCollectSiltAndWoodsGrowMoss()
    {
        var dry = SceneryContact.On(TerrainType.Sand);
        var bank = SceneryContact.On(TerrainType.Beach);
        var wood = SceneryContact.On(TerrainType.ForestFloor);
        var marsh = SceneryContact.On(TerrainType.Swamp);
        Assert.Equal(0f, dry.Dampness + dry.Moss);
        Assert.Equal(1f, SceneryContact.On(TerrainType.ShallowWater).Dampness);
        Assert.True(dry.Sediment >= bank.Sediment && bank.Sediment > wood.Sediment);
        Assert.True(wood.Moss > bank.Moss);
        Assert.True(marsh.Dampness > wood.Dampness && bank.Dampness > dry.Dampness);
    }
}
