using System.Numerics;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Battles;

public class FittedMotionTests
{
    private static MotionStyle Walker(float length, float scale = 1)
    {
        var pivots = new Dictionary<string, Vector3>(StringComparer.Ordinal)
        {
            ["Body_C"] = new Vector3(0, .39f, 0) * scale,
        };
        foreach (var side in new[] { "L", "R" })
        {
            var z = side == "L" ? -.08f : .08f;
            pivots["Thigh_" + side] = new Vector3(0, length + .05f, z) * scale;
            pivots["Shin_" + side] = new Vector3(.06f, length / 2 + .05f, z) * scale;
            pivots["Hoof_" + side] = new Vector3(0, .05f, z) * scale;
        }
        return MotionStyles.For("haven.footman").Bind(pivots);
    }

    [Fact]
    public void EverySkinHasASecondaryAction()
    {
        foreach (var creature in CreatureCatalog.Default.All)
            Assert.NotEqual(Habit.None, MotionStyles.For(creature.Id.Value).Habit);
    }

    [Theory]
    [InlineData(.36f)]
    [InlineData(.57f)]
    [InlineData(.7f)]
    public void FittedWalkingSolesStayLevelDuringSupportAndLiftOnReturn(float length)
    {
        var style = Walker(length);
        foreach (var side in new[] { -1, 1 })
        {
            var contacts = 0;
            var high = 0f;
            for (var i = 0; i <= 120; i++)
            {
                var move = new CreatureTravel(style, i / 120f, 1.5f, .6f, false);
                var hip = move.Rotation(CreatureJoint.Thigh, side).Pitch;
                var knee = hip + move.Rotation(CreatureJoint.Shin, side).Pitch;
                var sole = knee + move.Rotation(CreatureJoint.Hoof, side).Pitch;
                var height = length + move.Lift + .06f * (MathF.Sin(hip) - MathF.Sin(knee))
                    - length / 2 * (MathF.Cos(hip) + MathF.Cos(knee));
                Assert.True(height >= -.00001f);
                if (Math.Abs(sole) < .00001f && height < .00001f) contacts++;
                high = Math.Max(high, height);
            }
            Assert.True(contacts > 40);
            Assert.True(high > .09f * length);
        }
    }

    [Fact]
    public void StrideRespondsToAnatomyAndIgnoresExportScale()
    {
        var small = new CreatureTravel(Walker(.36f), .38f, 1, .6f, false);
        var tall = new CreatureTravel(Walker(.68f), .38f, 1, .6f, false);
        var rescaled = new CreatureTravel(Walker(.68f, 2), .38f, 1, .6f, false);
        Assert.NotEqual(small.Rotation(CreatureJoint.Thigh, 1), tall.Rotation(CreatureJoint.Thigh, 1));
        Assert.Equal(tall.Rotation(CreatureJoint.Thigh, 1), rescaled.Rotation(CreatureJoint.Thigh, 1));
    }

    [Theory]
    [InlineData(.36f, 6f, .60f)]
    [InlineData(.57f, 12f, .45f)]
    [InlineData(.70f, 3f, .15f)]
    public void FastSupportStaysFixedInWorldSpace(float length, float distance, float seconds)
    {
        var style = Walker(length);
        foreach (var side in new[] { -1, 1 })
        {
            var last = 0f;
            var supported = false;
            var held = 0;
            var lifted = false;
            for (var i = 0; i <= 600; i++)
            {
                var move = new CreatureTravel(style, i / 600f, distance, seconds, false);
                var hip = move.Rotation(CreatureJoint.Thigh, side).Pitch;
                var knee = hip + move.Rotation(CreatureJoint.Shin, side).Pitch;
                var sole = knee + move.Rotation(CreatureJoint.Hoof, side).Pitch;
                var height = length + move.Lift + .06f * (MathF.Sin(hip) - MathF.Sin(knee))
                    - length / 2 * (MathF.Cos(hip) + MathF.Cos(knee));
                var world = distance * move.Advance + .06f * (MathF.Cos(hip) - MathF.Cos(knee))
                    + length / 2 * (MathF.Sin(hip) + MathF.Sin(knee));
                var planted = Math.Abs(height) < .000001f && Math.Abs(sole) < .000001f;
                if (planted && supported)
                {
                    Assert.InRange(Math.Abs(world - last), 0, .00001f);
                    held++;
                }
                Assert.Equal(default, move.Rotation(CreatureJoint.Body, 0));
                Assert.Equal(0f, move.Sway);
                lifted |= height > .025f;
                last = world;
                supported = planted;
            }
            Assert.True(held > 12);
            Assert.True(lifted);
        }
    }

    [Fact]
    public void FrontAndRearHingesStayDistinctWhenTheSameJointKindIsReused()
    {
        var channels = MotionChannel.Read(["Hock_L", "Hock_L_front", "Hoof_R", "Hoof_R_front"]);
        Assert.NotEqual(channels[0], channels[1]);
        Assert.NotEqual(channels[2], channels[3]);
    }

    [Fact]
    public void NumberedTendrilsUndulateAtRestWithoutMovingWalkingFeet()
    {
        var style = MotionStyles.For("dungeon.spectator").Bind(new Dictionary<string, Vector3>(StringComparer.Ordinal)
        {
            ["Body_C"] = new(0, .39f, 0),
            ["Gaze_C"] = new(0, .9f, 0),
            ["Thigh_L_0"] = new(.17f, .66f, 0),
        });
        var rest = new CreatureRest(style, .43f, false);
        Assert.NotEqual(rest.Rotation(CreatureJoint.Thigh, -1), rest.Rotation(CreatureJoint.Thigh, -1, .5f));
        Assert.Equal(default, new CreatureRest(Walker(.5f), .43f, false).Rotation(CreatureJoint.Thigh, -1));
    }

    [Fact]
    public void ForeAndHindFeetAndUpperAndLowerArmsHaveIndependentChannels()
    {
        var channels = MotionChannel.Read(["Hoof_R_fore", "Hoof_R_rear", "UpperArm_L_high", "UpperArm_L_low"]);
        Assert.NotEqual(channels[0], channels[1]);
        Assert.NotEqual(channels[2], channels[3]);
        Assert.Equal(channels[0].Side, channels[1].Side);
    }
}
