using EternalWars.Core.Domain.Achievements;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The game's chronicle (ADR-490) and the achievements and lifetime statistics counted from it (ADR-491).</summary>
public class ChronicleTests
{
    [Fact]
    public void TheChronicle_TakesEveryPlayersStanding_AtTheStart_AndAtEachNewWeek()
    {
        var state = Create("A....", ".....", "....B");
        var session = Start(state);

        var start = state.Chronicle.Of(Blue).Weeks.Single();
        Assert.Equal(1, start.Day);
        Assert.Equal(ChronicleService.StandingOf(state, Blue).Army, start.Army);
        Assert.True(start.Army > 0);
        Assert.Equal(state.GetPlayer(Blue).Resources.Gold, start.Gold);
        Assert.Equal(1, start.Heroes);

        for (var day = 0; day < GameDate.DaysPerWeek; day++)
        {
            session.EndTurn();
            session.EndTurn();
        }

        Assert.Equal([1, 8], state.Chronicle.Of(Blue).Weeks.Select(w => w.Day));
        Assert.Equal([1, 8], state.Chronicle.Of(Red).Weeks.Select(w => w.Day));
        Assert.Equal(8, state.Chronicle.Of(Blue).Turns);
        Assert.Equal(7, state.Chronicle.Of(Red).Turns);
    }

    [Fact]
    public void ReopeningATurnOnTheSameDay_CountsItOnce()
    {
        var state = Create("A...B");
        var bus = new EternalWars.Core.Events.EventBus();
        new ChronicleService(state).SubscribeTo(bus);
        bus.Publish(new Core.Domain.Events.TurnStarted(Blue, GameDate.First));
        bus.Publish(new Core.Domain.Events.TurnStarted(Red, GameDate.First));
        bus.Publish(new Core.Domain.Events.TurnStarted(Blue, GameDate.First));
        Assert.Equal(1, state.Chronicle.Of(Blue).Turns);
        Assert.Equal(1, state.Chronicle.Of(Red).Turns);
    }

    [Fact]
    public void FlaggingAMine_CountsAsAPlaceFlagged_AndAddsToTheTerritory()
    {
        var state = Create("......", "......", "A....B");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 1, 0);
        var session = Start(state);

        session.MoveTo(A, mine.VisitPosition);

        Assert.Equal(1, state.Chronicle.Of(Blue).ObjectsFlagged);
        Assert.Equal(0, state.Chronicle.Of(Blue).TownsCaptured);
        Assert.Equal(1, ChronicleService.StandingOf(state, Blue).Territory);
    }

    [Fact]
    public void ALoadedGame_BuildsTheSameChronicle_AsItsCommandsReplay()
    {
        var state = Create("......", "......", "A....B");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 1, 0);
        var session = Start(state);
        session.MoveTo(A, mine.VisitPosition);
        session.EndTurn();

        var again = Create("......", "......", "A....B");
        Add<Mine>(again, BuiltInMapObjects.MineId(ResourceType.Gold), 1, 0);
        var replayed = Start(again);
        foreach (var command in session.CommandLog)
        {
            Assert.True(replayed.Execute(command).IsAccepted);
        }

        Assert.Equal(state.Chronicle.Of(Blue).Weeks, again.Chronicle.Of(Blue).Weeks);
        Assert.Equal(state.Chronicle.Of(Red).Turns, again.Chronicle.Of(Red).Turns);
        Assert.Equal(state.Chronicle.Of(Blue).ObjectsFlagged, again.Chronicle.Of(Blue).ObjectsFlagged);
    }

    [Fact]
    public void AWonGame_UnlocksVictor_AndCountsOnce()
    {
        var chronicle = new PlayerChronicle();
        var game = new FinishedGame(Won: true, Difficulty.Normal, Days: 40, chronicle);

        var (records, unlocked) = ProfileRecords.Empty.With(game, "game-1", "2026-12-05T10:00:00Z");
        var (again, none) = records.With(game, "game-1", "2026-12-05T11:00:00Z");

        Assert.Contains(unlocked, a => a.Id == "victor");
        Assert.DoesNotContain(unlocked, a => a.Id == "conqueror"); // Normal is not Hard
        Assert.DoesNotContain(unlocked, a => a.Id == "lightning-war"); // day 40 is past the first month
        Assert.Empty(none);
        Assert.Same(records, again);
        Assert.Equal(1, records.Statistics.GamesPlayed);
        Assert.Equal(1, records.Statistics.GamesWon);
        Assert.Equal(40, records.Statistics.FastestWin);
        Assert.Equal("2026-12-05T10:00:00Z", records.Unlocked["victor"]);
    }

    [Fact]
    public void ALostGame_StillCounts_TheLifetimeAchievementsComeFromTheSums()
    {
        var records = ProfileRecords.Empty;
        for (var i = 0; i < 9; i++)
        {
            records = records.With(new FinishedGame(false, Difficulty.Hard, 10, new PlayerChronicle()), $"g{i}", "t").Records;
        }

        var (after, unlocked) = records.With(new FinishedGame(false, Difficulty.Hard, 10, new PlayerChronicle()), "g9", "t");

        Assert.Equal(["veteran"], unlocked.Select(a => a.Id));
        Assert.Equal(10, after.Statistics.GamesLost);
        Assert.Null(after.Statistics.FastestWin);
        Assert.DoesNotContain("victor", after.Unlocked.Keys);
    }

    [Fact]
    public void EveryAchievement_HasAUniqueId_AName_AndADescription()
    {
        Assert.Equal(AchievementCatalog.All.Count, AchievementCatalog.All.Select(a => a.Id).Distinct().Count());
        Assert.All(AchievementCatalog.All, a =>
        {
            Assert.Matches("^[a-z]+(-[a-z]+)*$", a.Id);
            Assert.False(string.IsNullOrWhiteSpace(a.Name));
            Assert.EndsWith(".", a.Description, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void TheCountedGames_AreRememberedUpToTheirLimit()
    {
        var records = ProfileRecords.Empty;
        for (var i = 0; i < ProfileRecords.RememberedGames + 5; i++)
        {
            records = records.With(new FinishedGame(false, Difficulty.Easy, 1, new PlayerChronicle()), $"g{i}", "t").Records;
        }

        Assert.Equal(ProfileRecords.RememberedGames, records.Counted.Count);
        Assert.False(records.HasCounted("g0"));
        Assert.True(records.HasCounted($"g{ProfileRecords.RememberedGames + 4}"));
    }

    [Fact]
    public void TheGraphs_HaveALinePerPlayer_OverTheDaysOfTheStandings_UnderARoundCeiling()
    {
        var state = Create("A....", ".....", "....B");
        var session = Start(state);
        for (var day = 0; day < GameDate.DaysPerWeek; day++)
        {
            session.EndTurn();
            session.EndTurn();
        }

        var gold = ChronicleSeries.Of(state, ChronicleMetric.Gold);

        Assert.Equal([Blue, Red], gold.Lines.Select(l => l.Player));
        Assert.Equal([1, 8], gold.Lines[0].Points.Select(p => p.Day));
        Assert.Equal((1, 8), (gold.FirstDay, gold.LastDay));
        Assert.Equal(state.GetPlayer(Blue).Resources.Gold, gold.Lines[0].Last);
        Assert.True(gold.Ceiling >= gold.Lines.Max(l => l.Last));
        Assert.Equal(0f, gold.X(1));
        Assert.Equal(1f, gold.X(8));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(3, 5)]
    [InlineData(7, 10)]
    [InlineData(11, 20)]
    [InlineData(4300, 5000)]
    [InlineData(51000, 100000)]
    public void TheValueAxis_EndsAtTheNextRoundNumber(long highest, long ceiling) => Assert.Equal(ceiling, ChronicleSeries.NiceCeiling(highest));

    [Fact]
    public void AGraphOfASingleStanding_StillHasADayAxis()
    {
        var state = Create("A....", ".....", "....B");
        Start(state);

        var army = ChronicleSeries.Of(state, ChronicleMetric.Army);

        Assert.Equal((1, 2), (army.FirstDay, army.LastDay));
        Assert.InRange(army.Y(army.Lines[0].Last), 0.1f, 1f);
    }

    [Fact]
    public void AnEliminatedPlayersOtherHeroes_AreNotBeatenByTheLastBattlesWinner()
    {
        // Red loses with Bravo (LoseHero); Echo leaves the map with Red, beaten by no one.
        var state = Create("A.B", "...", "...");
        state.AddHero(new Hero(new HeroId(5), "Echo", Red, new MapPosition(2, 2), DefaultArmy()));
        state.Setup.SetRules(new ScenarioRules([], [ScenarioCondition.LoseHero(B, Red)]));
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var session = Start(state);

        session.MoveTo(A, new MapPosition(2, 0));
        session.AutoResolve();

        Assert.True(state.GetPlayer(Red).IsDefeated);
        Assert.Equal(1, state.Chronicle.Of(Blue).HeroesBeaten);
    }

    [Fact]
    public void ABattlesWinner_LaterEliminated_IsNotBeatenByItsLoser()
    {
        // Alpha beats Bravo; days later Blue runs out of time and Alpha leaves the map: Red did not beat it.
        var state = Create("A.B", "...", "...");
        state.AddHero(new Hero(new HeroId(5), "Echo", Red, new MapPosition(2, 2), DefaultArmy()));
        state.Setup.SetRules(new ScenarioRules([], [ScenarioCondition.TimeLimit(2, Blue)]));
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var session = Start(state);
        session.MoveTo(A, new MapPosition(2, 0));
        session.AutoResolve();

        for (var i = 0; i < 4 && !state.IsOver; i++)
        {
            session.EndTurn();
        }

        Assert.True(state.GetPlayer(Blue).IsDefeated);
        Assert.Equal(1, state.Chronicle.Of(Blue).HeroesBeaten);
        Assert.Equal(0, state.Chronicle.Of(Red).HeroesBeaten);
    }

    [Fact]
    public void EachTurnSlotsBattle_IsKeptApart_SoABattleEndingAfterAnothersStartIsCreditedToItsOwnSides()
    {
        // A simultaneous day (ADR-366): Blue's battle starts, then Red's in its own turn; Blue's ends after Red's started.
        var chronicle = new GameChronicle();
        chronicle.Started(Blue, (Blue, null));
        chronicle.Started(Red, (Red, null));
        chronicle.Started(null, (Red, Blue));

        Assert.Equal(Blue, chronicle.OwnerOf(EternalWars.Core.Domain.Battles.BattleSide.Attacker, Blue));
        Assert.Equal(Red, chronicle.OwnerOf(EternalWars.Core.Domain.Battles.BattleSide.Attacker, Red));
        Assert.Equal((Red, Blue), chronicle.BattleIn(null));
    }
}
