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
    [InlineData("haven.royal-griffin")]
    [InlineData("stronghold.thunderbird")]
    [InlineData("sylvan.phoenix")]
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
    public void EveryShippedCreatureUsesASkeletonAndExternalIdsCanStillUseGuards()
    {
        var rigs = CreatureCatalog.Default.All.Select(c => CreaturePose.RigFor(c.Id.Value)).ToArray();
        Assert.Equal(9, rigs.Count(r => r == CreatureRig.Dragon));
        Assert.Equal(4, rigs.Count(r => r == CreatureRig.Steed));
        Assert.Equal(2, rigs.Count(r => r == CreatureRig.Hydra));
        Assert.Equal(10, rigs.Count(CreaturePose.Feathered));
        Assert.Equal(189, rigs.Length);
        Assert.DoesNotContain(CreatureRig.None, rigs);
        Assert.Equal(CreatureRig.None, CreaturePose.RigFor("custom.wyvern"));
        Assert.Equal(CreatureRig.None, CreaturePose.RigFor("haven.unknown"));
    }

    [Theory]
    [InlineData(CreatureJoint.Cast)]
    [InlineData(CreatureJoint.Throw)]
    [InlineData(CreatureJoint.Gaze)]
    [InlineData(CreatureJoint.Pulse)]
    public void RangedJointsReturnFromTheReleasePose(CreatureJoint channel)
    {
        var aim = CreaturePose.Shot(1, releasing: false);
        Assert.True(aim.Rotation(channel, 1).Pitch > 0);
        Assert.Equal(aim.Rotation(channel, 1), CreaturePose.Shot(1, releasing: true).Rotation(channel, 1));
        Assert.Equal(default, CreaturePose.Shot(0, releasing: true).Rotation(channel, 1));
    }

    [Theory]
    [InlineData("neutral.wolf", "neutral.dire-wolf", CreatureRig.Wolf)]
    [InlineData("inferno.hell-hound", "inferno.cerberus", CreatureRig.Hound)]
    [InlineData("stronghold.wolf-rider", "stronghold.wolf-raider", CreatureRig.WolfMount)]
    [InlineData("dungeon.manticore", "dungeon.scorpicore", CreatureRig.Manticore)]
    [InlineData("sylvan.moon-doe", "sylvan.unicorn", CreatureRig.Courser)]
    [InlineData("inferno.hell-charger", "inferno.nightmare", CreatureRig.Courser)]
    [InlineData("swamp-bestiary.gorgon", "swamp-bestiary.mighty-gorgon", CreatureRig.Gorgon)]
    public void FourLeggedPairsKeepTheirTravelAndContactCues(string basic, string upgrade, CreatureRig rig)
    {
        foreach (var id in new[] { basic, upgrade })
        {
            Assert.Equal(rig, CreaturePose.RigFor(id));
            var creature = CreatureCatalog.Default.Get(id);
            Assert.Equal(rig == CreatureRig.Manticore, creature.IsFlying);
            var strike = BattleMotion.Strike(creature);
            var draw = new CreaturePose(Strike: strike.Approach(strike.Windup).Drive);
            var hit = new CreaturePose(Strike: strike.Approach(1).Drive);
            var joint = rig is CreatureRig.Courser or CreatureRig.Gorgon ? CreatureJoint.Ram : CreatureJoint.Bite;
            Assert.True(draw.Rotation(joint, 0).Pitch > 0);
            Assert.True(hit.Rotation(joint, 0).Pitch < 0);
            Assert.Equal(default, new CreaturePose(Strike: strike.Recover(1).Drive).Rotation(joint, 0));
        }
    }

    [Fact]
    public void PawsAlternateOnTheGroundAndFoldTogetherInFlight()
    {
        var running = new CreaturePose(Stride: 1);
        Assert.True(running.Rotation(CreatureJoint.Foreleg, 1).Pitch > 0);
        Assert.True(running.Rotation(CreatureJoint.Haunch, 1).Pitch < 0);
        Assert.True(running.Rotation(CreatureJoint.Haunch, -1).Pitch > 0);
        Assert.True(running.Rotation(CreatureJoint.Hock, 1).Pitch < 0);
        Assert.Equal(default, running.Rotation(CreatureJoint.Hock, -1));
        var flying = new CreaturePose(Glide: 1);
        Assert.True(flying.Rotation(CreatureJoint.Foreleg, 1).Pitch < 0);
        Assert.Equal(flying.Rotation(CreatureJoint.Foreleg, 1), flying.Rotation(CreatureJoint.Foreleg, -1));
    }

    [Fact]
    public void CerberusConvergesAndTheScorpionTailAndMammothTrunkSwingThroughContact()
    {
        var draw = new CreaturePose(Strike: -1);
        var hit = new CreaturePose(Strike: 1);
        Assert.True(draw.Rotation(CreatureJoint.Bite, 1).Yaw < 0);
        Assert.True(hit.Rotation(CreatureJoint.Bite, 1).Yaw > 0);
        Assert.Equal(-hit.Rotation(CreatureJoint.Bite, 1).Yaw, hit.Rotation(CreatureJoint.Bite, -1).Yaw);
        Assert.True(hit.Rotation(CreatureJoint.Bite, 0).Pitch < hit.Rotation(CreatureJoint.Bite, 1).Pitch);
        Assert.True(hit.Rotation(CreatureJoint.Sting, 0).Pitch < draw.Rotation(CreatureJoint.Sting, 0).Pitch);
        var sting = hit.Rotation(CreatureJoint.Sting, 0).Pitch + hit.Rotation(CreatureJoint.Barb, 0).Pitch;
        Assert.InRange(sting, 0.2f, 0.6f);
        Assert.Equal(CreatureRig.Mammoth, CreaturePose.RigFor("neutral.mammoth"));
        Assert.True(draw.Rotation(CreatureJoint.Tusk, 0).Pitch < 0);
        Assert.True(hit.Rotation(CreatureJoint.Tusk, 0).Pitch > 0);
        Assert.True(hit.Rotation(CreatureJoint.Trunk, 0).Pitch > hit.Rotation(CreatureJoint.TrunkTip, 0).Pitch);
    }

    [Theory]
    [InlineData("haven.footman", "haven.crusader", CreatureRig.Swordsman, CreatureJoint.Sword)]
    [InlineData("haven.pikeman", "haven.guardian", CreatureRig.Pikeman, CreatureJoint.Pike)]
    [InlineData("haven.zealot", "haven.inquisitor", CreatureRig.Hammer, CreatureJoint.Polearm)]
    [InlineData("haven.paladin", "haven.sacred-warrior", CreatureRig.Greatsword, CreatureJoint.Greatsword)]
    [InlineData("haven.radiant-spirit", null, CreatureRig.Celestial, CreatureJoint.Pike)]
    [InlineData("haven.seraph", null, CreatureRig.Celestial, CreatureJoint.Sword)]
    [InlineData("academy.iron-golem", "neutral.golden-golem", CreatureRig.Construct, CreatureJoint.Fist)]
    [InlineData("academy.animated-armor", null, CreatureRig.Construct, CreatureJoint.Sword)]
    [InlineData("inferno.pit-fiend", "inferno.pit-lord", CreatureRig.Fiend, CreatureJoint.Cleaver)]
    public void WeaponFollowsTheStackStrikeAndRecovers(string basic, string? upgrade, CreatureRig rig, CreatureJoint weapon)
    {
        foreach (var id in new[] { basic, upgrade }.OfType<string>())
        {
            Assert.Equal(rig, CreaturePose.RigFor(id));
            var strike = BattleMotion.Strike(CreatureCatalog.Default.Get(id));
            var raised = new CreaturePose(Strike: strike.Approach(strike.Windup).Drive).Rotation(weapon, 1);
            var hit = new CreaturePose(Strike: strike.Approach(1).Drive).Rotation(weapon, 1);
            Assert.True(weapon == CreatureJoint.Fist ? hit.Pitch > raised.Pitch : hit.Pitch < raised.Pitch);
            Assert.Equal(hit, new CreaturePose(Strike: strike.Recover(0).Drive).Rotation(weapon, 1));
            Assert.Equal(default, new CreaturePose(Strike: strike.Recover(1).Drive).Rotation(weapon, 1));
        }
    }

    [Theory]
    [InlineData("haven.archer", CreatureRig.Bow)]
    [InlineData("sylvan.hunter", CreatureRig.Bow)]
    [InlineData("sylvan.arcane-archer", CreatureRig.Bow)]
    [InlineData("haven.marksman", CreatureRig.Crossbow)]
    [InlineData("haven.monk", CreatureRig.Cleric)]
    [InlineData("haven.priest", CreatureRig.Cleric)]
    public void RangedWeaponsLevelBeforeRelease(string id, CreatureRig rig)
    {
        Assert.Equal(rig, CreaturePose.RigFor(id));
        var pose = CreaturePose.Shot(1, releasing: false);
        Assert.Equal(pose, CreaturePose.Shot(1, releasing: true));
        Assert.Equal(default, CreaturePose.Shot(0, releasing: true));
        var weapon = rig switch
        {
            CreatureRig.Crossbow => CreatureJoint.Stock,
            CreatureRig.Cleric => CreatureJoint.Prayer,
            _ => CreatureJoint.Bow,
        };
        if (rig == CreatureRig.Cleric)
            Assert.Equal(0, pose.Rotation(weapon, 1).Pitch + pose.Rotation(CreatureJoint.Censer, 1).Pitch);
        Assert.True(pose.Rotation(weapon, 0).Pitch > 0);
        var loose = CreaturePose.Shot(0.75f, releasing: true);
        Assert.True(loose.Rotation(weapon, 0).Pitch > 0);
        Assert.Equal(0, loose.Pull);
        if (rig == CreatureRig.Bow)
        {
            Assert.True(pose.Rotation(CreatureJoint.DrawArm, 0).Pitch < 0);
            Assert.Equal(default, loose.Rotation(CreatureJoint.DrawArm, 0));
        }
        Assert.Equal(default, pose.Rotation(CreatureJoint.Thigh, 1));
        Assert.Equal(default, pose.Rotation(CreatureJoint.Elbow, 1));
    }

    [Fact]
    public void TheFullHavenRosterHasCombatBodies()
    {
        var haven = CreatureCatalog.Default.All.Where(c => c.Id.Value.StartsWith("haven.", StringComparison.Ordinal)).ToArray();
        Assert.Equal(18, haven.Length);
        foreach (var creature in haven)
        {
            var rig = CreaturePose.RigFor(creature.Id.Value);
            Assert.NotEqual(CreatureRig.None, rig);
            Assert.Equal(creature.IsFlying, CreaturePose.Feathered(rig));
            Assert.Equal(creature.IsRanged, rig is CreatureRig.Bow or CreatureRig.Crossbow or CreatureRig.Cleric);
        }
    }

    [Fact]
    public void BothHavenLancesLevelAtContact()
    {
        var contact = new CreaturePose(Strike: 1);
        var seat = contact.Rotation(CreatureJoint.Body, 0).Pitch + contact.Rotation(CreatureJoint.Rider, 0).Pitch
            + contact.Rotation(CreatureJoint.Arm, 1).Pitch;
        Assert.InRange(1.516f + seat + contact.Rotation(CreatureJoint.Joust, 1).Pitch, -0.08f, 0.08f);
        Assert.InRange(-0.136f + seat + contact.Rotation(CreatureJoint.Couch, 1).Pitch, -0.08f, 0.08f);
    }

    [Theory]
    [InlineData("haven.griffin", "haven.royal-griffin", CreatureRig.Griffin)]
    [InlineData("sylvan.fire-bird", "sylvan.phoenix", CreatureRig.Firebird)]
    [InlineData("stronghold.roc", "stronghold.thunderbird", CreatureRig.Raptor)]
    [InlineData("sylvan.pegasus", "sylvan.silver-pegasus", CreatureRig.Pegasus)]
    public void FeatheredPairsShareTheFlightAndAttackCues(string basic, string upgrade, CreatureRig rig)
    {
        foreach (var id in new[] { basic, upgrade })
        {
            Assert.Equal(rig, CreaturePose.RigFor(id));
            var creature = CreatureCatalog.Default.Get(id);
            Assert.True(creature.IsFlying);
            var strike = BattleMotion.Strike(creature);
            var windup = strike.Approach(strike.Windup);
            var hit = strike.Approach(1);
            var draw = new CreaturePose(Beat: windup.Stroke, Strike: windup.Drive);
            var contact = new CreaturePose(Beat: hit.Stroke, Strike: hit.Drive);
            Assert.True(draw.Rotation(CreatureJoint.Talon, 0).Pitch < 0);
            Assert.True(contact.Rotation(CreatureJoint.Talon, 0).Pitch > 0);
            Assert.True(draw.Rotation(CreatureJoint.Fan, 1).Pitch > 0);
            Assert.True(contact.Rotation(CreatureJoint.Fan, 1).Pitch < 0);
        }
    }

    [Theory]
    [InlineData(0.15f, 0.25f)]
    [InlineData(0.30f, 0.25f)]
    [InlineData(0.60f, 0.125f)]
    public void FlightAndRebirthMoveBothWingsAndSettleAtRest(float seconds, float peak)
    {
        Assert.Equal(0f, CreaturePose.Wingbeat(0, seconds));
        Assert.Equal(0f, CreaturePose.Wingbeat(1, seconds));
        var up = new CreaturePose(Beat: CreaturePose.Wingbeat(peak, seconds), Glide: BattleMotion.Arc(peak));
        var down = new CreaturePose(Beat: CreaturePose.Wingbeat(peak * 3, seconds), Glide: BattleMotion.Arc(peak * 3));
        Assert.True(up.Rotation(CreatureJoint.Wing, 1).Roll < 0);
        Assert.True(down.Rotation(CreatureJoint.Wing, 1).Roll > 0);
        foreach (var joint in new[] { CreatureJoint.Wing, CreatureJoint.Forewing, CreatureJoint.Fan })
            Assert.Equal(-down.Rotation(joint, 1).Roll, down.Rotation(joint, -1).Roll);
        Assert.True(up.Rotation(CreatureJoint.Talon, 0).Pitch < 0);
        Assert.True(up.Rotation(CreatureJoint.HindLeg, 0).Pitch < 0);
        Assert.True(up.Rotation(CreatureJoint.Train, 1).Yaw > 0);
        Assert.True(up.Rotation(CreatureJoint.Primary, 1).Pitch > 0);
        Assert.True(down.Rotation(CreatureJoint.Primary, 1).Pitch < 0);
        Assert.Equal(-down.Rotation(CreatureJoint.Primary, -1).Pitch, down.Rotation(CreatureJoint.Primary, 1).Pitch);
        Assert.NotEqual(up.Rotation(CreatureJoint.Forewing, 1), up.Rotation(CreatureJoint.Fan, 1));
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
