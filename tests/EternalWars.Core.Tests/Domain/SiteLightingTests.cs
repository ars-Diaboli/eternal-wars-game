using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Domain;

public class SiteLightingTests
{
    [Fact]
    public void GateLampsFlankTheOpeningAndTheFurnaceBelongsOnlyToInferno()
    {
        foreach (var town in BuiltInMapObjects.PlayableTowns)
        {
            var lights = SiteLighting.For(BuiltInMapObjects.TownId(town)).ToArray();
            var lamps = lights.Where(s => s.Motion == SiteMotion.Lantern).ToArray();
            Assert.Equal(2, lamps.Length);
            Assert.True(lamps[0].X < 0);
            Assert.Equal(lamps[0] with { X = -lamps[0].X }, lamps[1]);
            Assert.True(lamps[0].Z > 1);
            Assert.Equal(town.Value == TownIds.Inferno, lights.Any(s => s.Motion == SiteMotion.Furnace));
            Assert.Equal(town.Value is TownIds.Haven or TownIds.Academy or TownIds.Inferno or TownIds.Stronghold,
                lights.Any(s => s.Motion == SiteMotion.Smoke));
        }
    }

    [Fact]
    public void OnlyTheDrawnModelGetsItsEffects()
    {
        var inn = BuiltInMapObjects.MapTavern;
        Assert.Single(SiteLighting.For(inn).ToArray(), s => s.Motion == SiteMotion.Smoke);
        Assert.Equal(SiteLighting.For(inn).ToArray(), SiteLighting.For(inn, TownIds.Sylvan).ToArray());
        Assert.Empty(SiteLighting.For(BuiltInMapObjects.Dwelling).ToArray());
        Assert.Contains(SiteLighting.For(BuiltInMapObjects.Dwelling, TownIds.Inferno).ToArray(), s => s.Motion == SiteMotion.Furnace);
        Assert.Single(SiteLighting.For(BuiltInMapObjects.WaterWheel).ToArray(), s => s.Motion == SiteMotion.Spray);
        Assert.DoesNotContain(SiteLighting.For(BuiltInMapObjects.Windmill).ToArray(), s => s.Motion == SiteMotion.Spray);
        Assert.Empty(SiteLighting.For(BuiltInMapObjects.TreasureChest).ToArray());
        Assert.Single(SiteLighting.For(BuiltInMapObjects.MysticalGarden).ToArray(), s => s.Motion == SiteMotion.Petals);
        Assert.Equal(2, SiteLighting.For(BuiltInMapObjects.Marketplace).Length);
        Assert.Equal(2, SiteLighting.For(BuiltInMapObjects.Marketplace, TownIds.Sylvan).Length);
    }

    [Fact]
    public void ThePortalAndShrineVariantsRetainTheirOwnLightColours()
    {
        var portals = new[] { BuiltInMapObjects.OneWayMonolithEntrance, BuiltInMapObjects.OneWayMonolithExit,
            BuiltInMapObjects.TwoWayMonolith, BuiltInMapObjects.TownGate };
        var shrines = Enumerable.Range(1, 3).Select(BuiltInMapObjects.ShrineId);
        Assert.Equal(4, portals.Select(id => Assert.Single(SiteLighting.For(id).ToArray(), s => s.Motion == SiteMotion.Portal).Rgb).Distinct().Count());
        Assert.Equal(3, shrines.Select(id => Assert.Single(SiteLighting.For(id).ToArray(), s => s.Motion == SiteMotion.Votive).Rgb).Distinct().Count());
    }

    [Fact]
    public void ConvertingADepositOrReopeningAMineChangesItsSources()
    {
        foreach (var resource in new[] { ResourceType.Mercury, ResourceType.Sulfur })
        {
            Assert.Empty(SiteLighting.For(DepositRules.Id(resource)).ToArray());
            Assert.Empty(SiteLighting.For(BuiltInMapObjects.AbandonedMineId(resource)).ToArray());
            Assert.Contains(SiteLighting.For(BuiltInMapObjects.MineId(resource)).ToArray(), s => s.Motion == SiteMotion.Furnace);
        }

        var vein = SiteLighting.For(DepositRules.Id(ResourceType.Crystal)).ToArray();
        Assert.NotEmpty(vein);
        Assert.All(vein, s => Assert.Equal(SiteMotion.Crystal, s.Motion));
    }
}
