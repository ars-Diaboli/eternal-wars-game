using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class MapSoundscapeTests
{
    private static LocalVoice[] Hear(GameState state, float x = 4, float y = 2, float zoom = 1, PlayerId? viewer = null,
        int level = 0, MapLayer hidden = MapLayer.None, Vector2? right = null)
    {
        var field = new MapSoundscape();
        field.Listen(state, viewer, level, new(x, y), right ?? Vector2.UnitX, zoom, hidden);
        return field.Voices.ToArray();
    }

    [Fact]
    public void TheSameWheelFollowsCameraPanAndYawAndFallsAwayAtOverview()
    {
        var state = Create("A..................B", "....................", "....................", "....................");
        Add<ResourceProvider>(state, BuiltInMapObjects.WaterWheel, 6, 1);
        var near = Assert.Single(Hear(state, 6));
        Assert.Equal(AmbienceBed.WaterWheel, near.Bed);
        var left = Assert.Single(Hear(state, 10));
        var right = Assert.Single(Hear(state, 3));
        Assert.True(left.Pan < 0 && right.Pan > 0);
        Assert.True(near.Gain > left.Gain);
        Assert.True(Assert.Single(Hear(state, 3, right: Vector2.Normalize(new Vector2(1, 1)))).Pan < right.Pan);
        Assert.True(Assert.Single(Hear(state, 6, zoom: .4f)).Gain < near.Gain * .3f);
        Assert.Empty(Hear(state, 18));
        Assert.Empty(Hear(state, hidden: MapLayer.Objects));
    }

    [Fact]
    public void RiverFollowsItsAudibleLengthWithoutStackingAndUsesOnlyExploredBanks()
    {
        var state = Create("A.......B", ".........", ".........", ".........", ".........");
        var ford = new MapPosition(4, 2);
        state.Map.SetRiver(ford, RiverType.Clear);
        var first = Assert.Single(Hear(state));
        Assert.Equal(AmbienceBed.River, first.Bed);
        for (var y = 0; y < 5; y++)
        {
            state.Map.SetRiver(new(4, y), RiverType.Clear);
        }

        Assert.Equal(first, Assert.Single(Hear(state)));
        Assert.Empty(Hear(state, viewer: Red));
        Assert.Empty(Hear(state, hidden: MapLayer.Rivers));
        state.Map.SetCorner(0, 4, 2, 24);
        state.Map.SetCorner(0, 5, 2, 24);
        state.Fog.MarkExplored(Blue, [ford]);
        Assert.Equal(first, Assert.Single(Hear(state, viewer: Blue)));
        state.Fog.MarkExplored(Blue, [new(4, 3)]);
        Assert.Contains(Hear(state, viewer: Blue), v => v.Bed == AmbienceBed.Waterfall);
        state.Map.SetRoad(ford, RoadType.Dirt);
        Assert.Equal(first, Assert.Single(Hear(state, viewer: Blue)));
    }

    [Fact]
    public void TheOutletWaitsForKnownBanksAndDoesNotSplashAtABridge()
    {
        var state = Create("A.......B", ".........", ".....~~..", ".........", ".........");
        var bank = new MapPosition(4, 2);
        state.Map.SetRiver(bank, RiverType.Clear);
        state.Map.SetRiver(bank.Offset(-1, 0), RiverType.Clear);
        for (var x = 3; x <= 5; x++)
        {
            state.Map.SetCorner(0, x, 2, 8);
            state.Map.SetCorner(0, x, 3, 8);
        }

        state.Fog.MarkExplored(Blue, [bank, bank.Offset(-1, 0), bank.Offset(1, 0)]);
        Assert.Equal(AmbienceBed.River, Assert.Single(Hear(state, viewer: Blue)).Bed);
        state.Fog.RevealAll(Blue);
        Assert.Contains(Hear(state, viewer: Blue), v => v.Bed == AmbienceBed.Waterfall);
        state.Map.SetRoad(bank, RoadType.Dirt);
        Assert.Equal(AmbienceBed.River, Assert.Single(Hear(state, viewer: Blue)).Bed);
    }

    [Fact]
    public void ReusingTheRegionalMixerClearsTheLastRegionAndRespectsSilentAir()
    {
        Dictionary<AmbienceBed, float> beds = [];
        var marsh = TerrainMix.Of(0, (TerrainType.Swamp, 1));
        Ambience.MixInto(marsh, 0, Atmospheres.Neutral, beds);
        Assert.Equal(1, beds[AmbienceBed.Marsh]);
        Ambience.MixInto(TerrainMix.Of(1, (TerrainType.Lava, 1)), 0, Atmospheres.Neutral, beds);
        Assert.Equal(0, beds[AmbienceBed.Marsh]);
        Assert.Equal(1, beds[AmbienceBed.Cave]);
        Ambience.MixInto(marsh, 0, Atmospheres.Neutral with { Sound = 0 }, beds);
        Assert.All(beds.Values, gain => Assert.Equal(0, gain));
        Assert.Equal("water-wheel", SoundCues.FileName(AmbienceBed.WaterWheel));
    }

    [Fact]
    public void ARememberedMillNeedsSightAndALiveMillNeedsAVisibleMemoryEntry()
    {
        var state = Create(GameOptions.Default with { FogMode = FogMode.ShroudWithRefog },
            "A.......B", ".........", ".........", ".........");
        var mill = Add<ResourceProvider>(state, BuiltInMapObjects.Windmill, 3, 1);
        var cell = mill.Position;
        state.Fog.MarkExplored(Blue, [cell]);
        state.Fog.SetSight(Blue, [cell]);
        Assert.Empty(Hear(state, viewer: Blue));
        state.Memory.Set(Blue, KnownObject.Of(mill));
        Assert.Equal(AmbienceBed.Windmill, Assert.Single(Hear(state, viewer: Blue)).Bed);
        state.Fog.SetSight(Blue, []);
        Assert.NotNull(state.Memory.At(Blue, cell));
        Assert.Empty(Hear(state, viewer: Blue));
    }

    [Fact]
    public void OnlyTheShownLevelIsHeardAndEmptyShroudHasNoAtmosphere()
    {
        var state = CreateLevels(["A.......B", ".........", "........."], [".........", ".........", "........."]);
        state.Map.SetRiver(new(4, 1), RiverType.Lava);
        var field = new MapSoundscape();
        field.Listen(state, null, 0, new(4, 1), Vector2.UnitX, 1);
        Assert.Equal(AmbienceBed.Lava, Assert.Single(field.Voices.ToArray()).Bed);
        field.Listen(state, null, 1, new(4, 1), Vector2.UnitX, 1);
        Assert.True(field.Voices.IsEmpty);
        Assert.Equal(1f, Ambience.Mix(field.Ground, 0)[AmbienceBed.Cave]);
        field.Listen(state, Red, 1, new(4, 1), Vector2.UnitX, 1);
        var storm = Atmospheres.Neutral with { Wind = 2, Fire = 1 };
        Assert.All(Ambience.Mix(field.Ground, 0, storm).Values, gain => Assert.Equal(0f, gain));
    }

    [Theory]
    [InlineData(TerrainType.Sand, AmbienceBed.Sand)]
    [InlineData(TerrainType.Rock, AmbienceBed.Scree)]
    [InlineData(TerrainType.ForestFloor, AmbienceBed.Leaves)]
    [InlineData(TerrainType.Lava, AmbienceBed.Lava)]
    public void LocalTerrainAddsDetailOnTheCorrectSide(TerrainType terrain, AmbienceBed expected)
    {
        var state = Create("A.......B", ".........", ".........");
        state.Map.SetTerrain(new(1, 1), terrain);
        var sound = Assert.Single(Hear(state));
        Assert.Equal(expected, sound.Bed);
        Assert.True(sound.Pan < 0);
    }

    [Fact]
    public void SnowSoftensTheGroundAndNearbyMechanisms()
    {
        var state = Create("A.......B", ".........", ".........");
        Add<ResourceProvider>(state, BuiltInMapObjects.Windmill, 3, 1);
        var before = Assert.Single(Hear(state));
        for (var y = 0; y < state.Map.Height; y++)
        {
            for (var x = 0; x < state.Map.Width; x++)
            {
                state.Map.SetTerrain(new(x, y), TerrainType.Snow);
            }
        }

        Assert.True(Assert.Single(Hear(state)).Gain < before.Gain * .8f);
        var snow = TerrainMix.Of(0, (TerrainType.Snow, 1));
        Assert.InRange(Ambience.Mix(snow, 0, Atmospheres.Neutral)[AmbienceBed.Wind], .5f, .8f);
    }

    [Fact]
    public void AWorkshopIsHeardButAnAbandonedPitIsQuiet()
    {
        var state = Create("A............B", "..............", "..............", "..............");
        Add<MapObject>(state, BuiltInMapObjects.AbandonedMineId(ResourceType.Ore), 1, 1);
        Assert.Empty(Hear(state));
        Add<MapObject>(state, BuiltInMapObjects.WarMachineFactory, 7, 1);
        Assert.Equal(AmbienceBed.Hammer, Assert.Single(Hear(state)).Bed);
    }

    [Fact]
    public void ABusyDistrictKeepsOnlyTheStrongestDistinctFamiliesAndBoundsTheirPower()
    {
        var state = Create("A...............B", ".................", ".................", ".................",
            ".................", ".................", ".................");
        Add<ResourceProvider>(state, BuiltInMapObjects.Windmill, 3, 1);
        Add<ResourceProvider>(state, BuiltInMapObjects.WaterWheel, 6, 1);
        Add<MapObject>(state, BuiltInMapObjects.MapTavern, 8, 3);
        Add<MapObject>(state, BuiltInMapObjects.ShrineId(1), 4, 4);
        state.Map.SetRiver(new(5, 3), RiverType.Clear);
        state.Map.SetTerrain(new(13, 1), TerrainType.Sand);
        var voices = Hear(state, 6, 3, 1.4f);
        Assert.Equal(MapSoundscape.Limit, voices.Length);
        Assert.Distinct(voices.Select(v => v.Bed));
        Assert.InRange(voices.Sum(v => v.Gain * v.Gain), .7f, 1.00001f);
        Assert.DoesNotContain(voices, v => v.Bed == AmbienceBed.Sand);
        Assert.All(voices, v => Assert.InRange(v.Pan, -.87f, .87f));
        Assert.Contains(Hear(state, 8, 4), v => v.Bed == AmbienceBed.Settlement);
        Assert.Contains(Hear(state, 4, 5), v => v.Bed == AmbienceBed.Magic);
    }
}
