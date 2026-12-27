using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Campaigns;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Scenarios;

/// <summary>
/// The prologue (CAMP-1, ADR-118, ADR-474): Border Watch's first map and the game's tutorial. It validates, its hints are hint messages, and the
/// AI playing both sides takes the keep, which wins the map.
/// </summary>
public class PrologueTests
{
    private static GameState Map(GameOptions? options = null) =>
        MapConverter.ToGameState(MapConverter.ToDocument(BorderWatchCampaign.CreateMap(BorderWatchCampaign.Prologue)), options: options);

    [Fact]
    public void TheMap_HasNoValidatorErrors_PassesTheEventChecks_AndKeepsItsHintsThroughTheMapFormat()
    {
        var state = BorderWatchCampaign.CreateMap(BorderWatchCampaign.Prologue);

        Assert.DoesNotContain(MapValidator.Validate(state), i => i.Severity == IssueSeverity.Error);
        Assert.Empty(MapEventRules.Problems(state, state.MapEvents.Set));
        Assert.Empty(MapEventChecks.Warnings(state, state.MapEvents.Set));
        var hints = Hints(state);
        Assert.True(hints >= 6, $"{hints} hints");
        Assert.Equal(hints, Hints(Map()));
        Assert.Equal(BorderWatchCampaign.Prologue, BorderWatchCampaign.Campaign.Maps[0].Map);
    }

    [Fact]
    public void DayOne_TellsTheStory_ThenShowsTheHints_EachMarkedAHint()
    {
        var session = new GameSession(Map(new GameOptions(Seed: 1)));
        session.Start();

        var shown = new List<MapEventDecision>();
        while (session.State.PendingDecision is MapEventDecision { IsQuestion: false } message)
        {
            shown.Add(message);
            session.Execute(new AnswerMapEventCommand(session.State.CurrentPlayer.Id, 0)).ThrowIfRejected();
        }

        Assert.NotEmpty(shown[0].Dialogue);
        Assert.False(shown[0].Hint);
        Assert.All(shown.Skip(1), m => Assert.True(m.Hint));
        Assert.Equal(3, shown.Count(m => m.Hint)); // moving, ending the day, the town
    }

    [Fact]
    public void AHintMessage_AsksWithTheHintMark_AndAPlainMessageWithout()
    {
        var state = Map(new GameOptions(Seed: 1));
        state.Setup.SetMapEvents(state.MapEvents.Set with
        {
            Cells = [],
            Events =
            [
                new MapEventDefinition("both", MapEventKind.Player,
                    [new MessageAction("A plain message."), new MessageAction("A hint.") { Hint = true }, new EnableEventAction(null, false)]),
            ],
        });
        var session = new GameSession(state);
        session.Start();

        var plain = Assert.IsType<MapEventDecision>(session.State.PendingDecision);
        session.Execute(new AnswerMapEventCommand(session.State.CurrentPlayer.Id, 0)).ThrowIfRejected();
        var hint = Assert.IsType<MapEventDecision>(session.State.PendingDecision);

        Assert.False(plain.Hint);
        Assert.True(hint.Hint);
        Assert.NotEqual(plain with { Text = hint.Text }, hint);
    }

    [Theory] // The computer can lose its main army. Exercise winning routes under both pickup rules.
    [InlineData(1UL, GameStateDigest.CurrentVersion)]
    [InlineData(2UL, GameStateDigest.CurrentVersion)]
    [InlineData(3UL, GameStateDigest.SixthVersion)]
    public void TwoComputerPlayers_TakeTheKeep_AndWinTheMap_WithinFourWeeks(ulong seed, int version)
    {
        var state = Map(new GameOptions(Seed: seed, Difficulty: Difficulty.Easy));
        var session = GameSession.FromRecord(state, version);
        var ai = new AdventureAi(session, controlHumanSlots: true);
        session.Start();
        while (!state.IsOver && state.Date.AbsoluteDay <= 28)
        {
            Assert.True(ai.PlayTurn(), $"the AI got stuck on {state.Date}");
        }

        Assert.True(state.Outcome is { HasWinner: true }, $"day {state.Date.AbsoluteDay}: no winner");
        Assert.Equal([state.Players[0].Id], state.Outcome!.Winners);
        Assert.Equal(state.Players[0].Id, state.ObjectsOf<Town>().Single(t => t.TownType == TownIds.Necropolis).Owner);
        Assert.Equal(0, ai.Refused);
    }

    [Fact]
    public void ASaveFromBeforeThePrologue_GoesOnAtItsMap()
    {
        var campaign = BorderWatchCampaign.Campaign;
        var atTheGate = CampaignRules.Start(Difficulty.Normal) with { Map = 1, Days = [9] }; // the Ashen Gate, when it was the second map

        var moved = CampaignRules.Realign(campaign, atTheGate, BorderWatchCampaign.AshenGate);

        Assert.Equal(2, moved.Map);
        Assert.Equal([0, 9], moved.Days);
        var current = CampaignRules.Start(Difficulty.Normal) with { Map = 1, Days = [5] };
        Assert.Same(current, CampaignRules.Realign(campaign, current, BorderWatchCampaign.GreyFord));
        Assert.Same(current, CampaignRules.Realign(campaign, current, "a map of another campaign"));
    }

    private static int Hints(GameState state) =>
        state.MapEvents.Set.Events.Sum(e => MapEventTree.Actions(e).OfType<MessageAction>().Count(m => m.Hint));
}
