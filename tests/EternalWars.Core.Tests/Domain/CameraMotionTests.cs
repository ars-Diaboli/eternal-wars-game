using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class CameraMotionTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(60)]
    [InlineData(144)]
    public void KeyReleaseEasesWithoutChangingTheTrip(int fps)
    {
        var velocity = 0f;
        var dt = 1f / fps;
        var travel = CameraMotion.Pan(1, ref velocity, dt);
        Assert.InRange(travel, 0.00001f, dt - 0.00001f);
        for (var i = 1; i < fps; i++) travel += CameraMotion.Pan(1, ref velocity, dt);
        Assert.True(travel < 1f);
        for (var i = 0; i < fps; i++) travel += CameraMotion.Pan(0, ref velocity, dt);
        Assert.Equal(0f, velocity);
        Assert.Equal(1f, travel, 4);
    }

    [Fact]
    public void ZoomCanAccumulateAndReverseWithoutOverstepping()
    {
        var speed = 0f;
        var at = CameraMotion.Zoom(16, 14.5f, ref speed, 0.05f);
        Assert.InRange(at, 14.51f, 15.99f);
        var closer = CameraMotion.Zoom(at, 6, ref speed, 0.05f);
        Assert.InRange(closer, 6.01f, at);
        var back = CameraMotion.Zoom(closer, 40, ref speed, 0.05f);
        Assert.InRange(back, closer, 39.99f);
        Assert.Equal(40f, CameraMotion.Zoom(back, 40, ref speed, 1f));
        Assert.Equal(0f, speed);
    }

    [Fact]
    public void LiftIsBoundedAndFadesTowardOverview()
    {
        Assert.Equal(0f, CameraMotion.Lift(-1, 6));
        Assert.Equal(0.75f, CameraMotion.Lift(10, 6));
        Assert.InRange(CameraMotion.Lift(1, 16), 0.1f, 0.28f);
        Assert.Equal(0f, CameraMotion.Lift(10, 40));
    }
}
