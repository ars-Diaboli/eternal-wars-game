using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Battles;

public class BattleMotionTests
{
    [Theory]
    [InlineData(0.5f)]
    [InlineData(6f)]
    [InlineData(18f)]
    public void FlightLeavesAndReturnsToTheFootprint(float distance)
    {
        Assert.Equal(0f, BattleMotion.Flight(distance, 0));
        Assert.Equal(0f, BattleMotion.Flight(distance, 1));
        Assert.Equal(BattleMotion.Flight(distance, 0.25f), BattleMotion.Flight(distance, 0.75f));
        Assert.InRange(BattleMotion.Flight(distance, 0.5f), 0.35f, 1.65f);
    }

    [Fact]
    public void ThrowingArmLobsAboveArrowsAndFlatFire()
    {
        Assert.Equal(0f, BattleMotion.Arc(0));
        Assert.Equal(1f, BattleMotion.Arc(0.5f));
        Assert.Equal(0f, BattleMotion.Arc(1));
        var arrow = BattleMotion.ShotRise(null, 12);
        Assert.True(BattleMotion.ShotRise(WarMachineKind.Catapult, 12) > arrow);
        foreach (var kind in WarMachines.OffensiveByTown.Values.Distinct().Except([WarMachineKind.Catapult]))
        {
            Assert.InRange(BattleMotion.ShotRise(kind, 12), 0.01f, arrow);
        }
    }
}
