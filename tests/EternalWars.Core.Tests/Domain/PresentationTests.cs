using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The engine-free parts of the presentation: the walk's and the camera's easing (ADR-485), the sounds of events and the ambient mix (ADR-486),
/// the colour grade (ADR-488) and the week's light (ADR-489).
/// </summary>
public class PresentationTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AStep_GoesFrom0To1_NeverBack(bool first, bool last)
    {
        Assert.Equal(0f, StepEasing.Along(0f, first, last), 4);
        Assert.Equal(1f, StepEasing.Along(1f, first, last), 4);
        var before = 0f;
        for (var i = 1; i <= 100; i++)
        {
            var along = StepEasing.Along(i / 100f, first, last);
            Assert.True(along >= before - 1e-5f, $"{first}/{last} went back at {i}");
            before = along;
        }
    }

    [Fact]
    public void TheWalk_StartsStill_EndsStill_AndKeepsItsPaceWhereStepsMeet()
    {
        const float h = 0.001f;
        float Speed(float t, bool first, bool last) => (StepEasing.Along(Math.Min(1f, t + h), first, last) - StepEasing.Along(Math.Max(0f, t - h), first, last)) / (Math.Min(1f, t + h) - Math.Max(0f, t - h));

        Assert.Equal(0f, Speed(0f, first: true, last: false), 1); // starts from standing
        Assert.Equal(1f, Speed(1f, first: true, last: false), 1); // reaches the steady pace for the next step
        Assert.Equal(1f, Speed(0f, first: false, last: true), 1); // the last step starts at the steady pace
        Assert.Equal(0f, Speed(1f, first: false, last: true), 1); // and stops
        Assert.Equal(0f, Speed(0f, first: true, last: true), 1);
        Assert.Equal(0f, Speed(1f, first: true, last: true), 1);
    }

    [Fact]
    public void TheCamerasGlide_LandsStill_AndNeverOvershoots()
    {
        var before = 0f;
        for (var i = 0; i <= 100; i++)
        {
            var g = StepEasing.Glide(i / 100f);
            Assert.InRange(g, before - 1e-5f, 1f);
            before = g;
        }

        Assert.Equal(1f, StepEasing.Glide(1f), 4);
    }

    [Theory]
    [InlineData(170f, -170f, 0.5f, 180f)] // the short way round, across 180°
    [InlineData(-90f, 0f, 1f, 0f)]
    [InlineData(10f, 30f, 0.5f, 20f)]
    public void ATurn_TakesTheShortWayRound(float from, float to, float t, float expected) =>
        Assert.Equal(expected, ((StepEasing.Turn(from, to, t) % 360f) + 360f) % 360f % 360f, 3);

    [Fact]
    public void TheWeek_DawnsOnDayOne_AndDusksOnDaySeven()
    {
        var dawn = WeekLight.OfDay(1);
        var dusk = WeekLight.OfDay(7);

        Assert.Equal(WeekLight.Day, WeekLight.OfDay(3));
        Assert.True(dawn.SunElevation < WeekLight.Day.SunElevation);
        Assert.True(dusk.SunElevation < WeekLight.Day.SunElevation);
        Assert.Equal(1f, dusk.Dusk);
        Assert.Equal(0f, WeekLight.Day.Dusk);
        Assert.Equal(dusk, WeekLight.OfDay(14)); // every week alike
        Assert.Equal(dawn, WeekLight.Of(new GameDate(8)));
        Assert.Equal(dusk, dawn.Towards(dusk, 1f));
        Assert.Equal(dawn, dawn.Towards(dusk, 0f));
    }

    [Fact]
    public void TheNeutralGrade_ChangesNoColour_AndADesertGradeWarms()
    {
        var grey = new Rgb(0.4f, 0.5f, 0.6f);
        var sand = ColourGrade.For(TerrainMix.Of(0, (TerrainType.Sand, 1f)));
        var snow = ColourGrade.For(TerrainMix.Of(0, (TerrainType.Snow, 1f)));

        Assert.Equal(grey, ColourGrade.Neutral.Apply(grey));
        Assert.True(sand.Apply(grey).R > grey.R && sand.Apply(grey).B < grey.B);
        Assert.True(snow.Apply(grey).B > grey.B);
        Assert.Equal(ColourGrade.Underground, ColourGrade.For(TerrainMix.Of(1)));
    }

    [Fact]
    public void TheTerrainMix_WeighsTheTilesRoundThePoint_AndLeavesOutTheMapsOutside()
    {
        var state = Create(
            "~~~~....",
            "~~~~....",
            "~~~~....",
            "~~~~....");

        var mix = TerrainMix.Around(state.Map, 0, 0f, 0f, radius: 3, step: 1);
        var middle = TerrainMix.Around(state.Map, 0, 3.5f, 1.5f, radius: 2, step: 1);

        Assert.Equal(1f, mix.Shares.Values.Sum(), 3);
        Assert.True(mix[TerrainType.Water] > 0.9f);
        Assert.InRange(middle[TerrainType.Water], 0.3f, 0.7f);
    }

    [Fact]
    public void TheTerrainMix_LeavesOutTheTilesNotKnown()
    {
        var state = Create(
            "~~~~....",
            "~~~~....",
            "~~~~....",
            "~~~~....");

        var mix = TerrainMix.Around(state.Map, 0, 3.5f, 1.5f, radius: 3, step: 1, known: p => p.X >= 4);

        Assert.Equal(0f, mix[TerrainType.Water]);
        Assert.Equal(1f, mix.Shares.Values.Sum(), 3);
    }

    [Fact]
    public void TheAmbience_FollowsTheGround_AndTheBirdsGiveWayToCricketsAtDusk()
    {
        var meadow = TerrainMix.Of(0, (TerrainType.Grass, 1f));
        var day = Ambience.Mix(meadow, dusk: 0f);
        var evening = Ambience.Mix(meadow, dusk: 1f);
        var coast = Ambience.Mix(TerrainMix.Of(0, (TerrainType.Water, 0.5f), (TerrainType.Grass, 0.5f)), 0f);
        var below = Ambience.Mix(TerrainMix.Of(1, (TerrainType.Subterranean, 1f)), 0f);

        Assert.Equal(1f, day[AmbienceBed.Meadow]);
        Assert.Equal(0f, day[AmbienceBed.Crickets]);
        Assert.Equal(0f, evening[AmbienceBed.Meadow]);
        Assert.Equal(1f, evening[AmbienceBed.Crickets]);
        Assert.True(coast[AmbienceBed.Surf] > 0.5f);
        Assert.Equal(1f, below[AmbienceBed.Cave]);
        Assert.Equal(0f, below[AmbienceBed.Meadow]);
    }

    [Fact]
    public void Events_SoundTheirCues_AndABattleSoundsOfVictoryOrDefeatForWhoPlaysHere()
    {
        var state = Create("A.B");
        var session = Start(state);
        bool BlueHere(PlayerId p) => p == Blue;

        Assert.Equal(SoundCue.Step, SoundCues.Of(new HeroMoved(A, new(0, 0), new(1, 0), 100), state, BlueHere));
        Assert.Equal(SoundCue.Coins, SoundCues.Of(new ResourcePileCollected(A, new(1), ResourceType.Gold, 500), state, BlueHere));
        Assert.Equal(SoundCue.Pickup, SoundCues.Of(new ResourcePileCollected(A, new(1), ResourceType.Ore, 5), state, BlueHere));
        Assert.Equal(SoundCue.TurnStart, SoundCues.Of(new TurnStarted(Blue, GameDate.First), state, BlueHere));
        Assert.Null(SoundCues.Of(new TurnStarted(Red, GameDate.First), state, BlueHere));
        Assert.Equal(SoundCue.GameWon, SoundCues.Of(new GameEnded([Blue], KeyedLine.Written("won"), GameDate.First), state, BlueHere));
        Assert.Equal(SoundCue.GameLost, SoundCues.Of(new GameEnded([Red], KeyedLine.Written("won"), GameDate.First), state, BlueHere));

        // the chronicle knows the sides of the battle last started
        session.Execute(new EternalWars.Core.Domain.Commands.MoveHeroCommand(Blue, A, new(2, 0)));
        Assert.Equal((Blue, Red), state.Chronicle.BattleIn(state.SlotPlayer));
        var won = SoundCues.Of(new BattleEnded(BattleSide.Attacker, BattleEndReason.Defeated, [], 0), state, BlueHere);
        var lost = SoundCues.Of(new BattleEnded(BattleSide.Defender, BattleEndReason.Defeated, [], 0), state, BlueHere);
        Assert.Equal(SoundCue.Victory, won);
        Assert.Equal(SoundCue.Defeat, lost);
    }

    [Fact]
    public void TheCues_FilesAreNamedInKebabCase()
    {
        Assert.Equal("fire-spell", SoundCues.FileName(SoundCue.FireSpell));
        Assert.Equal("step", SoundCues.FileName(SoundCue.Step));
        Assert.Equal("underground", SoundCues.FileName(MusicMood.Underground));
        Assert.Equal("crickets", SoundCues.FileName(AmbienceBed.Crickets));
        Assert.True(SoundCues.IsBattle(SoundCue.FireSpell));
        Assert.False(SoundCues.IsBattle(SoundCue.Step));
        Assert.True(SoundCues.IsInterface(SoundCue.Click));
    }
}
