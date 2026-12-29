using System.Numerics;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Battles;

public class TravelProfileTests
{
    [Fact]
    public void EveryFlyerFloaterAndSerpentHasItsOwnTravel()
    {
        var profiles = new HashSet<TravelProfile>();
        var paths = new HashSet<(float, float, JointAngles)>();
        foreach (var actor in CreatureCatalog.Default.All)
        {
            var style = MotionStyles.For(actor.Id.Value);
            if (!actor.IsFlying && style.Gait is not (Gait.Float or Gait.Slither))
            {
                Assert.Null(style.Travel);
                continue;
            }

            Assert.NotNull(style.Travel);
            Assert.True(profiles.Add(style.Travel), actor.Id.Value);
            var frame = new CreatureTravel(style, .43f, 1.5f, .60f, actor.IsFlying);
            Assert.True(paths.Add((frame.Sway, frame.Lift, frame.Rotation(CreatureJoint.Body, 0))), actor.Id.Value);
        }
        Assert.Equal(64, profiles.Count);
    }

    [Fact]
    public void FlightLeavesAndMeetsTheGroundWithoutAVerticalKick()
    {
        foreach (var t in new[] { .0001f, .9999f })
            Assert.InRange(BattleMotion.Flight(9, t), 0, .000001f);
    }

    [Fact]
    public void StrokeUsesFittedSpanAndFaerieWingPairsBeatSeparately()
    {
        static CreatureTravel Flight(float span)
        {
            var style = MotionStyles.For("dragon-utopia.faerie-dragon").Bind(new Dictionary<string, Vector3>(StringComparer.Ordinal)
            {
                ["Body_C"] = new(0, .39f, 0),
                ["Wing_L"] = new(0, .8f, -.1f),
                ["Forewing_L"] = new(0, .8f, -.1f - span),
            });
            return new(style, .32f, 2, .5f, true);
        }

        var shortWing = Flight(.23f);
        var longWing = Flight(.6f);
        Assert.NotEqual(shortWing.Rotation(CreatureJoint.Wing, 1), longWing.Rotation(CreatureJoint.Wing, 1));
        var pair = MotionChannel.Read(["Forewing_L_upper", "Forewing_L_lower"]);
        Assert.NotEqual(longWing.Rotation(pair[0].Joint, pair[0].Side, pair[0].Offset),
            longWing.Rotation(pair[1].Joint, pair[1].Side, pair[1].Offset));
    }

    [Theory]
    [InlineData("academy.naga")]
    [InlineData("academy.naga-queen")]
    [InlineData("dungeon.medusa")]
    [InlineData("dungeon.putrid-medusa")]
    [InlineData("dragon-utopia.haspid")]
    [InlineData("dragon-utopia.royal-haspid")]
    public void CoilsTurnOnTheGroundAsTheHeadLeads(string id)
    {
        var style = MotionStyles.For(id);
        var separation = 0f;
        for (var i = 1; i < 60; i++)
        {
            var move = new CreatureTravel(style, i / 60f, 2, .6f, false);
            Assert.Equal(0, move.Lift);
            foreach (var joint in new[] { CreatureJoint.Body, CreatureJoint.Tail, CreatureJoint.Train })
            {
                var a = move.Rotation(joint, 0);
                Assert.Equal(0, a.Pitch);
                Assert.Equal(0, a.Roll);
            }
            separation = Math.Max(separation, Math.Abs(move.Rotation(CreatureJoint.Tail, 0).Yaw
                - move.Rotation(CreatureJoint.Skull, 0).Yaw));
        }
        Assert.True(separation > .15f);
    }

    [Fact]
    public void EyeTendrilsAndWeaverFeetFollowInSequence()
    {
        var eye = new CreatureTravel(MotionStyles.For("dungeon.beholder"), .46f, 2, .6f, false);
        Assert.NotEqual(eye.Rotation(CreatureJoint.Thigh, 1, -.4f), eye.Rotation(CreatureJoint.Thigh, 1, .4f));
        var spider = new CreatureTravel(MotionStyles.For("necropolis.fate-weaver"), .8f, 2, .6f, true);
        Assert.True(spider.Rotation(CreatureJoint.Toe, 1, -1).Pitch > spider.Rotation(CreatureJoint.Toe, 1, 1).Pitch);
    }
}
