using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Battles;

public class AttackProfileTests
{
    [Fact]
    public void EverySkinHasACloseAttackAndOnlyShootersHaveARelease()
    {
        var profiles = new HashSet<AttackProfile>();
        var unknown = MotionStyles.For("custom.unknown").Action;
        foreach (var actor in CreatureCatalog.Default.All)
        {
            var profile = MotionStyles.For(actor.Id.Value).Action;
            Assert.NotEqual(unknown, profile);
            Assert.True(profiles.Add(profile), actor.Id.Value);
            Assert.Equal(actor.IsRanged, profile.Release != ReleaseForm.None);
            Assert.Equal(profile.Windup, BattleMotion.Strike(actor).Windup);
            Assert.InRange(profile.Windup, .2f, .55f);
            Assert.InRange(profile.Carry, .1f, .45f);
        }
    }

    [Fact]
    public void RangedBearingAndBraceMeetAtTheCachedSocketAndReturnToRest()
    {
        foreach (var actor in CreatureCatalog.Default.All.Where(c => c.IsRanged))
        {
            var style = MotionStyles.For(actor.Id.Value);
            var shot = new CreatureAttack(style, default, 1, false, true);
            var release = shot with { Recovery = true, Progress = 0 };
            Assert.Equal(1, shot.Aim);
            Assert.Equal(-.055f, shot.Reach);
            Assert.Equal(shot.Aim, release.Aim);
            Assert.Equal(shot.Reach, release.Reach);
            Assert.Equal(1, (release with { Progress = .18f }).Aim);
            foreach (var rest in new[] { shot with { Progress = 0 }, release with { Progress = 1 } })
            {
                Assert.Equal(0, rest.Aim);
                Assert.Equal(0, rest.Reach);
            }
        }
    }

    [Fact]
    public void BowIsLevelBeforeFullDrawAndStaysUpUntilTheStringReturns()
    {
        var style = MotionStyles.For("haven.archer");
        var aim = new CreatureAttack(style, default, .78f, false, true);
        var release = aim with { Progress = .25f, Recovery = true };
        Assert.InRange(aim.Pull, .6f, .95f);
        Assert.Equal(0, release.Pull);
        Assert.True(aim.Rotation(CreatureJoint.Bow, 0).Pitch > .45f);
        Assert.True(release.Rotation(CreatureJoint.Bow, 0).Pitch > .36f);
    }

    [Fact]
    public void CrossbowKicksBackWhileAHeavedStoneCarriesTheThrowerForward()
    {
        var stock = new CreatureAttack(MotionStyles.For("haven.marksman"), default, .12f, true, true);
        var stone = new CreatureAttack(MotionStyles.For("stronghold.cyclops"), default, .34f, true, true);
        Assert.True(stock.Reach < -.055f);
        Assert.True(stone.Reach > 0);
    }

    [Fact]
    public void OuterHeadsAndBladeRowsFollowSeparatePathsBeforeTheSharedImpact()
    {
        static CreatureAttack Swing(string id)
        {
            var strike = BattleMotion.Strike(CreatureCatalog.Default.Get(id));
            return new(MotionStyles.For(id), strike.Approach(.6f), .6f, false, false);
        }

        var hydra = Swing("swamp-bestiary.chaos-hydra");
        Assert.NotEqual(hydra.Rotation(CreatureJoint.Neck, 1, .5f), hydra.Rotation(CreatureJoint.Neck, 1, 1));
        var naga = Swing("academy.naga-queen");
        Assert.NotEqual(naga.Rotation(CreatureJoint.UpperArm, 1, -1), naga.Rotation(CreatureJoint.UpperArm, 1, 1));
    }
}
