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
    [InlineData("haven.footman", 5, ArmyFormation.Loose, RankSpacing.Open)]
    [InlineData("haven.footman", 7, ArmyFormation.Loose, RankSpacing.Close)]
    [InlineData("haven.footman", 2, ArmyFormation.Tight, RankSpacing.Close)]
    [InlineData("haven.footman", 1, ArmyFormation.Tight, RankSpacing.Open)]
    [InlineData("haven.griffin", 7, ArmyFormation.Loose, RankSpacing.Packed)]
    public void FitUsesOpeningTroopsAndIgnoresMachines(string id, int count, ArmyFormation formation, RankSpacing spacing)
    {
        var battle = TestBattle.Create().State;
        battle.Attacker = battle.Attacker with { Formation = formation };
        var troop = new BattleStackSpec(CreatureCatalog.Default.Get(id), 100, 0);
        battle.PendingStacks = ([.. Enumerable.Repeat(troop, count), BattleStackSpec.Of(WarMachineKind.Ballista)], [troop]);
        Assert.Equal(spacing, BattleMotion.Spacing(battle, BattleSide.Attacker));
        Assert.Equal(RankSpacing.Open, BattleMotion.Spacing(battle, BattleSide.Defender));
    }

    [Fact]
    public void TouchingRanksLimitHeightWithoutEnlargingWideBodies()
    {
        var flyer = BattleMotion.GuardScale(RankSpacing.Packed, true, 1.5f, 0.6f, 1f);
        var walker = BattleMotion.GuardScale(RankSpacing.Packed, false, 1.5f, 0.6f, 1f);
        Assert.True(flyer < walker);
        Assert.True(walker < BattleMotion.GuardScale(RankSpacing.Close, true, 1.5f, 0.6f, 1f));
        Assert.Equal(BattleMotion.GuardScale(RankSpacing.Close, false, 1.5f, 1.2f, 0.6f),
            BattleMotion.GuardScale(RankSpacing.Packed, false, 1.5f, 1.2f, 0.6f));
    }

    [Theory]
    [InlineData("haven.footman")]
    [InlineData("haven.champion")]
    [InlineData("sylvan.pegasus")]
    [InlineData("academy.iron-golem")]
    [InlineData("necropolis.bone-dragon")]
    [InlineData("neutral.wolf")]
    public void StrikeMeetsRecoveryAtContactAndReturnsToRest(string id)
    {
        var creature = CreatureCatalog.Default.Get(id);
        var strike = BattleMotion.Strike(creature);
        Assert.Equal(default, strike.Approach(0));
        Assert.True(strike.Approach(strike.Windup).Reach < 0);
        Assert.Equal(-1f, strike.Approach(strike.Windup).Drive);
        Assert.Equal(1f, strike.Approach(1).Drive);
        Assert.Equal(1f, strike.Approach(0.5f).Aim);
        Assert.Equal(1f, strike.Approach(1).Aim);
        Assert.Equal(strike.Approach(1), strike.Recover(0));
        Assert.InRange(strike.Approach(1).Reach, 0.1f, creature.Size.Cells() * BattleLandscape.CellSize / 2);
        Assert.Equal(creature.IsFlying, strike.Approach(1).Stroke != 0);
        Assert.Equal(default, strike.Recover(1));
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
    public void OnlyAuthoredSilhouettesUseJointedModels()
    {
        var rigs = CreatureCatalog.Default.All.Select(c => CreaturePose.RigFor(c.Id.Value)).ToArray();
        Assert.Equal(7, rigs.Count(r => r == CreatureRig.Dragon));
        Assert.Equal(4, rigs.Count(r => r == CreatureRig.Steed));
        Assert.Equal(2, rigs.Count(r => r == CreatureRig.Hydra));
        Assert.Equal(CreatureRig.None, CreaturePose.RigFor("sylvan.pegasus"));
        Assert.Equal(CreatureRig.None, CreaturePose.RigFor("dragon-utopia.faerie-dragon"));
    }

    [Fact]
    public void TheWingStrokeMirrorsAndTheJawClosesAtContact()
    {
        var flap = new CreaturePose(Beat: 1);
        var wing = flap.Rotation(CreatureJoint.Shoulder, 1).Roll;
        Assert.True(wing < 0);
        Assert.Equal(-wing, flap.Rotation(CreatureJoint.Shoulder, -1).Roll);
        Assert.True(flap.Rotation(CreatureJoint.Wrist, 1).Roll > 0);
        Assert.True(new CreaturePose(Strike: -1).Rotation(CreatureJoint.Jaw, 0).Pitch < 0);
        Assert.True(new CreaturePose(Strike: 1).Rotation(CreatureJoint.Jaw, 0).Pitch > 0);
    }

    [Fact]
    public void RiderCouchesTheLanceWhileTheHorseStepsOnOppositeDiagonals()
    {
        var charge = new CreaturePose(Stride: 1, Strike: 1);
        Assert.True(charge.Rotation(CreatureJoint.Rider, 0).Pitch < 0);
        Assert.True(charge.Rotation(CreatureJoint.Arm, 0).Pitch > 0);
        Assert.True(charge.Rotation(CreatureJoint.Lance, 0).Pitch < 0);
        Assert.True(charge.Rotation(CreatureJoint.Shin, 1).Pitch < 0);
        Assert.Equal(default, charge.Rotation(CreatureJoint.Shin, -1));
    }

    [Fact]
    public void HydraCentreHeadLeadsTheFanAndAllJointsCanReset()
    {
        var pose = new CreaturePose(Strike: 0.5f);
        var heads = new[] { -1f, -0.5f, 0f, 0.5f, 1f }.Select(f => pose.Rotation(CreatureJoint.Neck, f)).ToArray();
        Assert.Equal(5, heads.Distinct().Count());
        Assert.True(heads[2].Pitch < heads[1].Pitch && heads[1].Pitch < heads[0].Pitch);
        Assert.Equal(-heads[0].Yaw, heads[4].Yaw);
        foreach (var joint in Enum.GetValues<CreatureJoint>())
            Assert.Equal(default, default(CreaturePose).Rotation(joint, 1));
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
