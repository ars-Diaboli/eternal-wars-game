using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Battles;

public class CreatureMotionTests
{
    private static readonly CreatureJoint[] Joints = Enum.GetValues<CreatureJoint>();

    [Fact]
    public void EveryBuiltInCreatureHasItsOwnTimedMotion()
    {
        var styles = CreatureCatalog.Default.All.Select(c => MotionStyles.For(c.Id.Value)).ToArray();
        Assert.DoesNotContain(MotionStyles.For("custom.unknown"), styles);
        Assert.Distinct(styles);
        foreach (var style in styles)
        {
            Assert.InRange(style.Period, 4.5f, 9f);
            Assert.InRange(style.Energy, .6f, 1.4f);
            Assert.InRange(style.Weight, .1f, 1f);
            Assert.InRange(style.Lead, 0f, 1f);
        }
    }

    [Fact]
    public void IdleClosesWithoutAJumpEvenOnDelayedJoints()
    {
        foreach (var creature in CreatureCatalog.Default.All)
        {
            var style = MotionStyles.For(creature.Id.Value);
            var start = new CreatureRest(style, 0, creature.IsFlying);
            var end = new CreatureRest(style, 1, creature.IsFlying);
            var before = new CreatureRest(style, .99999f, creature.IsFlying);
            Assert.Equal(start.Lift, end.Lift);
            Assert.InRange(MathF.Abs(start.Lift - before.Lift), 0f, .001f);
            foreach (var joint in Joints)
            {
                var a = start.Rotation(joint, 1, .7f);
                var b = before.Rotation(joint, 1, .7f);
                Assert.Equal(a, end.Rotation(joint, 1, .7f));
                Assert.True(MathF.Abs(a.Roll - b.Roll) < .002f && MathF.Abs(a.Yaw - b.Yaw) < .002f
                    && MathF.Abs(a.Pitch - b.Pitch) < .002f, $"{creature.Id} jumps at {joint}");
            }
        }
    }

    [Fact]
    public void IdleDistinguishesFloatingBodiesSpiderLegsAndHydraHeads()
    {
        var spectator = MotionStyles.For("dungeon.spectator");
        var spider = MotionStyles.For("necropolis.death-weaver");
        var hydra = MotionStyles.For("swamp-bestiary.hydra");
        var stagger = 0f;
        for (var i = 0; i < 32; ++i)
        {
            var phase = i / 32f;
            Assert.True(new CreatureRest(spectator, phase, false).Lift > 0);
            var legs = new CreatureRest(spider, phase, true);
            Assert.Equal(default, legs.Rotation(CreatureJoint.Shoulder, 1));
            Assert.Equal(default, legs.Rotation(CreatureJoint.Wrist, 1));
            var heads = new CreatureRest(hydra, phase, false);
            var left = heads.Rotation(CreatureJoint.Neck, 0, -.7f);
            var right = heads.Rotation(CreatureJoint.Neck, 0, .7f);
            stagger = Math.Max(stagger, MathF.Abs(left.Yaw - right.Yaw));
        }
        Assert.True(stagger > .01f);
    }

    [Theory]
    [InlineData(.5f, .15f)]
    [InlineData(6f, .6f)]
    public void TravelAdvancesSmoothlyAndSettlesAtBothEnds(float distance, float seconds)
    {
        foreach (var creature in CreatureCatalog.Default.All)
        {
            var style = MotionStyles.For(creature.Id.Value);
            var previous = 0f;
            for (var i = 0; i <= 32; ++i)
            {
                var t = i / 32f;
                var frame = new CreatureTravel(style, t, distance, seconds, creature.IsFlying);
                Assert.InRange(frame.Advance - previous, 0f, .04f);
                previous = frame.Advance;
                Assert.InRange(frame.Sway, -.09f, .09f);
                var path = creature.IsFlying ? BattleMotion.Flight(distance, t) : 0f;
                Assert.InRange(frame.Lift - path, 0f, creature.IsFlying ? .04f : .07f);
                if (i is 0 or 32)
                {
                    Assert.Equal(t, frame.Advance);
                    Assert.Equal(0f, frame.Lift);
                    Assert.Equal(0f, frame.Sway);
                    AssertPose(frame);
                }
            }
        }
    }

    [Fact]
    public void WalkingAlternatesTheSupportLeg()
    {
        var style = MotionStyles.For("haven.footman");
        var leftBends = false;
        var rightBends = false;
        for (var i = 1; i < 32; ++i)
        {
            var step = new CreatureTravel(style, i / 32f, 2, .5f, false);
            var left = step.Rotation(CreatureJoint.Shin, -1).Pitch;
            var right = step.Rotation(CreatureJoint.Shin, 1).Pitch;
            Assert.Equal(0f, Math.Max(left, right));
            leftBends |= left < -.2f;
            rightBends |= right < -.2f;
        }
        Assert.True(leftBends && rightBends);
    }

    [Fact]
    public void MeleeMeetsTheAuthoredContactPoseAndReturnsToRest()
    {
        foreach (var creature in CreatureCatalog.Default.All)
        {
            var style = MotionStyles.For(creature.Id.Value);
            var strike = BattleMotion.Strike(creature);
            var hit = strike.Approach(1);
            var contact = new CreaturePose(Turn: hit.Turn, Beat: hit.Stroke, Strike: hit.Drive);
            AssertPose(new CreatureAttack(style, strike.Approach(0), 0, false, false));
            AssertPose(new CreatureAttack(style, hit, 1, false, false), contact, style.BladeLift);
            AssertPose(new CreatureAttack(style, strike.Recover(0), 0, true, false), contact, style.BladeLift);
            AssertPose(new CreatureAttack(style, strike.Recover(1), 1, true, false));
        }
    }

    [Fact]
    public void FootmanBringsHisLowGuardUpToTheTarget()
    {
        var creature = CreatureCatalog.Default.Get("haven.footman");
        var motion = new CreatureAttack(MotionStyles.For(creature.Id.Value),
            BattleMotion.Strike(creature).Approach(1), 1, false, false);
        var pitch = -.33f; // Modelled blade angle.
        foreach (var joint in new[] { CreatureJoint.Body, CreatureJoint.Spine, CreatureJoint.UpperArm,
            CreatureJoint.Elbow, CreatureJoint.Sword })
            pitch += motion.Rotation(joint, 1).Pitch;
        Assert.InRange(pitch, -.1f, .1f);
    }

    [Fact]
    public void DwarfLeadsWithTheHammerHeadAtImpact()
    {
        var creature = CreatureCatalog.Default.Get("academy.dwarf");
        var style = MotionStyles.For(creature.Id.Value);
        var strike = BattleMotion.Strike(creature);
        foreach (var swing in new[] { new CreatureAttack(style, strike.Approach(1), 1, false, false),
                                      new CreatureAttack(style, strike.Recover(0), 0, true, false) })
        {
            var pitch = .86f; // Grip to head in the fitted hammer's rest pose.
            foreach (var joint in new[] { CreatureJoint.Body, CreatureJoint.Spine, CreatureJoint.UpperArm,
                CreatureJoint.Elbow, CreatureJoint.Sword })
                pitch += swing.Rotation(joint, 1).Pitch;
            Assert.InRange(pitch, -.20f, .20f);
        }
    }

    [Fact]
    public void FootmanCarriesTheBladePastContactBeforeReturningToGuard()
    {
        var creature = CreatureCatalog.Default.Get("haven.footman");
        var style = MotionStyles.For(creature.Id.Value);
        var strike = BattleMotion.Strike(creature);
        var swing = new CreatureAttack(style, strike.Approach(.7f), .7f, false, false);
        var follow = new CreatureAttack(style, strike.Recover(.3f), .3f, true, false);
        var before = swing.Rotation(CreatureJoint.Sword, 1).Yaw;
        var after = follow.Rotation(CreatureJoint.Sword, 1).Yaw;
        Assert.True(before > .05f && after < -.05f);
    }

    [Fact]
    public void EveryShooterMatchesTheCachedMuzzleOnBothSidesOfRelease()
    {
        var fullDraw = CreaturePose.Shot(1, false);
        foreach (var creature in CreatureCatalog.Default.All.Where(c => c.IsRanged))
        {
            var style = MotionStyles.For(creature.Id.Value);
            var aim = new CreatureAttack(style, default, 1, false, true);
            var release = new CreatureAttack(style, default, 0, true, true);
            Assert.Equal(1f, aim.Pull);
            Assert.Equal(1f, release.Pull);
            AssertPose(aim, fullDraw);
            AssertPose(release, fullDraw);
            AssertPose(aim with { Progress = 0 });
            AssertPose(release with { Progress = 1 });
            var recoil = release with { Progress = .25f };
            Assert.Equal(0f, recoil.Pull);
            Assert.NotEqual(default, recoil.Rotation(CreatureJoint.Spine, 0));
        }
    }

    [Fact]
    public void HitRecoilsAndRecoversWhileDefeatStaysDown()
    {
        foreach (var creature in CreatureCatalog.Default.All)
        {
            var style = MotionStyles.For(creature.Id.Value);
            AssertPose(new CreatureReaction(style, 0, false));
            AssertPose(new CreatureReaction(style, 0, true));
            Assert.True(new CreatureReaction(style, .2f, false).Reach < 0);
            var recovered = new CreatureReaction(style, 1, false);
            Assert.Equal(0f, recovered.Reach);
            Assert.Equal(0f, recovered.Lift);
            AssertPose(recovered);
            var fallen = new CreatureReaction(style, 1, true);
            Assert.True(fallen.Lift < -.1f);
            var body = fallen.Rotation(CreatureJoint.Body, 0);
            Assert.True(Math.Max(MathF.Abs(body.Roll), MathF.Abs(body.Pitch)) > .5f);
        }
    }

    private static void AssertPose(ICreatureMovement frame, CreaturePose expected = default, float bladeLift = 0)
    {
        foreach (var joint in Joints)
        {
            for (var side = -1; side <= 1; ++side)
            {
                var target = expected.Rotation(joint, side);
                var arm = .36f * bladeLift;
                if (joint == CreatureJoint.Elbow) target = target with { Pitch = target.Pitch + arm };
                if (joint == CreatureJoint.Sword) target = target with { Pitch = target.Pitch + (bladeLift - arm) };
                var actual = frame.Rotation(joint, side, side * .7f);
                if (target != actual)
                    Assert.Fail($"{frame} at {joint}, side {side}: expected {target}, got {actual}");
            }
        }
    }
}
