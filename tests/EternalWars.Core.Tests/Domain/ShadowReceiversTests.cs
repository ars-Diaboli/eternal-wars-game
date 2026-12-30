using System.Numerics;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class ShadowReceiversTests
{
    private static readonly Vector3 Tree = new(3, 2, 8);

    private static GameState World()
    {
        var dry = Enumerable.Repeat(".................", 17).ToArray();
        var shore = dry.ToArray();
        shore[8] = "........~........";
        return TestWorld.CreateLevels(dry, shore);
    }

    private static ShadowFrustum View(ShadowReceivers? receivers, int level = 0, float distance = 15, Vector3? eye = null)
    {
        var view = new ShadowFrustum();
        var y = -level * 20;
        Plane[] planes = [new(Vector3.UnitX, -9), new(-Vector3.UnitX, 7), new(Vector3.UnitZ, -9),
            new(-Vector3.UnitZ, 7), new(Vector3.UnitY, -y - 15), new(-Vector3.UnitY, y - 2)];
        view.Set(planes, new(1, -1, 0), y - 2, distance, receivers: receivers, level: level, eye: eye ?? new(8, y + 15, 8));
        return view;
    }

    [Fact]
    public void OnlyBuriedOffscreenShadowsDisappearWhenTheirReceiversAreKnown()
    {
        var world = World();
        var receivers = new ShadowReceivers(world.Map, 1, 20);
        receivers.SetViewer(world.Fog, TestWorld.Blue);
        var view = View(receivers);
        Assert.True(view.CanReach(Tree, Vector3.Zero));
        receivers.Reveal(world.Fog.RevealAll(TestWorld.Blue));
        Assert.False(view.CanReach(Tree, Vector3.Zero));
        Assert.True(view.CanReach(Tree, new(0, 2, 0))); // Taller crowns still reach the ground.
        Assert.True(view.CanReach(new(8, 0, 8), Vector3.Zero)); // Directly visible.
        Assert.True(view.CanReach(new(4, 2, 8), Vector3.Zero)); // Soft fringe and landscape margin.

        receivers.SetViewer(world.Fog, TestWorld.Red);
        Assert.True(view.CanReach(Tree, Vector3.Zero));
        receivers.SetViewer(world.Fog, TestWorld.Blue);
        Assert.False(view.CanReach(Tree, Vector3.Zero));
    }

    [Fact]
    public void WaterAndUncertainViewsKeepFullReach()
    {
        var world = World();
        world.Fog.RevealAll(TestWorld.Blue);
        var receivers = new ShadowReceivers(world.Map, 1, 20);
        receivers.SetViewer(world.Fog, TestWorld.Blue);
        Assert.True(View(null).CanReach(Tree, Vector3.Zero));
        Assert.False(View(receivers, distance: 28).CanReach(Tree, Vector3.Zero));
        Assert.True(View(receivers, level: 1).CanReach(Tree - (20 * Vector3.UnitY), Vector3.Zero));
        Assert.True(View(receivers, distance: 7).CanReach(Tree, Vector3.Zero));
        Assert.True(View(receivers, distance: float.PositiveInfinity).CanReach(Tree, Vector3.Zero));
        Assert.True(View(receivers, eye: new(-1, 15, 8)).CanReach(Tree, Vector3.Zero));
        Assert.True(View(receivers, eye: new(8, 5, 8)).CanReach(Tree, Vector3.Zero));
    }

    [Fact]
    public void DeepRock_ShadowCutUsesTheLowerShownGround()
    {
        var world = World();
        var map = world.Map;
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
            map.SetTerrain(new(x, y), TerrainType.Rock);
        ReliefShaper.FromTerrain(map);
        world.Fog.RevealAll(TestWorld.Blue);
        var receivers = new ShadowReceivers(map, 1, 20);
        receivers.SetViewer(world.Fog, TestWorld.Blue);
        var floor = (ShownRelief.At(map, 0, 8, 8) / ReliefLimits.StepsPerCell) - LandscapeSurface.Amplitude;
        var point = new Vector3(8, floor, 8);
        Assert.False(receivers.BelowGround(0, point, point, Vector3.Zero));
        Assert.True(receivers.BelowGround(0, point - Vector3.UnitY, point - Vector3.UnitY, Vector3.Zero));
    }

    [Fact]
    public void LowestGroundAcrossTheWholeSweptFootprintGovernsTheCut()
    {
        var world = World();
        var map = world.Map;
        for (var y = 0; y <= map.Height; y++)
        for (var x = 0; x <= map.Width; x++)
            map.SetCorner(0, x, y, 16);
        map.SetCorner(0, 14, 8, 0);
        world.Fog.RevealAll(TestWorld.Blue);
        var receivers = new ShadowReceivers(map, 1, 20);
        receivers.SetViewer(world.Fog, TestWorld.Blue);
        var view = View(receivers);
        Assert.False(view.CanReach(new(4.8f, 2, 8), Vector3.Zero));
        Assert.True(view.CanReach(new(4.8f, 2, 8), new(0.5f, 0, 0)));
    }
}
