using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Battles;

public class BattleMotionTests
{
    [Fact]
    public void OpposingCountsMoveOntoTheirOwnPlatesAtContact()
    {
        var left = new CellRect(3, 5, 2, 2);
        var right = new CellRect(5, 6, 4, 4);
        Assert.True(BattleMotion.ReadoutStrip(left, BattleSide.Attacker).Intersects(right));
        Assert.True(BattleMotion.ReadoutStrip(right, BattleSide.Defender).Intersects(left));
        Assert.False(BattleMotion.ReadoutStrip(left, BattleSide.Defender).Intersects(right));
        Assert.False(BattleMotion.ReadoutStrip(left, BattleSide.Attacker).Intersects(right with { X = 6 }));
    }

    [Theory]
    [InlineData(5, ArmyFormation.Loose, false)]
    [InlineData(7, ArmyFormation.Loose, true)]
    [InlineData(2, ArmyFormation.Tight, true)]
    [InlineData(1, ArmyFormation.Tight, false)]
    public void FitUsesOpeningTroopsAndIgnoresMachines(int count, ArmyFormation formation, bool close)
    {
        var battle = TestBattle.Create().State;
        battle.Attacker = battle.Attacker with { Formation = formation };
        var troop = new BattleStackSpec(CreatureCatalog.Default.Get("haven.footman"), 100, 0);
        battle.PendingStacks = ([.. Enumerable.Repeat(troop, count), BattleStackSpec.Of(WarMachineKind.Ballista)], [troop]);
        Assert.Equal(close, BattleMotion.CloseRanks(battle, BattleSide.Attacker));
        Assert.False(BattleMotion.CloseRanks(battle, BattleSide.Defender));
    }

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
