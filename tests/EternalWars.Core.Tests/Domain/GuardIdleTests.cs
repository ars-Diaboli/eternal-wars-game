using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class GuardIdleTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheLoopClosesForEveryJointAndSide(bool flying)
    {
        var start = new CreatureRest(MotionStyles.For("haven.archer"), 0, flying);
        var end = new CreatureRest(MotionStyles.For("haven.archer"), 1, flying);
        Assert.Equal(start.Lift, end.Lift, 5);
        foreach (var joint in Enum.GetValues<CreatureJoint>())
        foreach (var side in new[] { -1, 0, 1 })
        {
            var a = start.Rotation(joint, side);
            var b = end.Rotation(joint, side);
            Assert.Equal(a.Pitch, b.Pitch, 5);
            Assert.Equal(a.Yaw, b.Yaw, 5);
            Assert.Equal(a.Roll, b.Roll, 5);
        }
    }

    [Fact]
    public void FeetStayPlantedAndFlyersClearTheGround()
    {
        var samples = Enumerable.Range(0, 48).Select(i => new CreatureRest(MotionStyles.For("haven.archer"), i / 48f, false)).ToArray();
        foreach (var rest in samples)
        {
            Assert.Equal(0, rest.Lift);
            foreach (var leg in new[] { CreatureJoint.Body, CreatureJoint.Thigh, CreatureJoint.Shin,
                         CreatureJoint.Hoof, CreatureJoint.HindLeg, CreatureJoint.Foreleg, CreatureJoint.Haunch })
                Assert.Equal(default, rest.Rotation(leg, 1));
            var air = rest with { Flying = true };
            Assert.InRange(air.Lift, -0.054f, 0.054f);
            Assert.Equal(air.Rotation(CreatureJoint.Wing, 1).Roll, -air.Rotation(CreatureJoint.Wing, -1).Roll);
        }
        Assert.Contains(samples, s => (s with { Flying = true }).Lift > 0.04f);
        Assert.Contains(samples, s => s.Rotation(CreatureJoint.Skull, 0).Yaw > 0.1f);
        Assert.Contains(samples, s => s.Rotation(CreatureJoint.Skull, 0).Yaw < -0.1f);
    }

    [Theory]
    [InlineData(1.5f, 2, 1)]
    [InlineData(1.5f, 4, 1)]
    [InlineData(3.2f, 4.2f, 9.3f)]
    public void FitLimitsWeaponsAndWingsRegardlessOfSourceUnits(float metres, float height, float span)
    {
        var scale = GuardIdle.Scale(metres, height, span);
        Assert.InRange(height * scale, 0.01f, 1.481f);
        Assert.InRange(span * scale, 0.01f, 1.781f);
        Assert.Equal(scale, GuardIdle.Scale(metres * 2, height * 2, span * 2) * 2);
        Assert.True(GuardIdle.Size(CreatureSize.Small) < GuardIdle.Size(CreatureSize.Medium));
        Assert.True(GuardIdle.Size(CreatureSize.Medium) < GuardIdle.Size(CreatureSize.Large));
    }
}
