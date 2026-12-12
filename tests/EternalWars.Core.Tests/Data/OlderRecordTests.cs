using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// A record written before the rules refused a command that changes nothing (ADR-525) may hold such a command: the game took it and logged it.
/// Replayed now, its refusal is passed over, since the game it leads to is the same; a record of today holding one has diverged.
/// </summary>
public class OlderRecordTests
{
    [Fact]
    public void ARecordOfAnOlderBuild_HoldingACommandThatChangesNothing_StillReplays()
    {
        var (older, _, played) = RecordsWithAnUnchangedSetting();

        var replayed = GameReplay.Replay(older);
        var viewer = ReplayPlayer.Open(older);
        while (viewer.Step())
        {
        }

        Assert.Equal(GameStateDigest.Compute(played.State), GameStateDigest.Compute(replayed.State));
        Assert.Equal(GameStateDigest.Compute(played.State), GameStateDigest.Compute(viewer.Session.State));
        Assert.Equal(played.CommandLog.Count, replayed.CommandLog.Count); // the command that changed nothing is not in the game's log again
    }

    [Fact]
    public void ARecordOfToday_HoldingACommandThatChangesNothing_HasDiverged()
    {
        var (_, today, _) = RecordsWithAnUnchangedSetting();

        var failure = Assert.Throws<InvalidOperationException>(() => GameReplay.Replay(today));

        Assert.Contains("diverged at command 0", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARefusalOfAnyOtherKind_IsADivergence_InAnOlderRecordToo()
    {
        var (older, _, _) = RecordsWithAnUnchangedSetting();
        var nobody = new PlayerId(7);
        var wrong = older with { Commands = [new EndTurnCommand(nobody), .. older.Commands] };

        Assert.Throws<InvalidOperationException>(() => GameReplay.Replay(wrong));
    }

    /// <summary>
    /// A short game (one move), and its record twice with the mover's auto combat set to the mode it has as the first command: once as a build
    /// before digest version 4 wrote it, once as today's.
    /// </summary>
    private static (GameRecordDocument Older, GameRecordDocument Today, GameSession Played) RecordsWithAnUnchangedSetting()
    {
        var map = MapConverter.ToDocument(Create("A...", "...B"));
        var session = new GameSession(MapConverter.ToGameState(map));
        session.Start();
        var mover = session.State.CurrentPlayer;
        var unchanged = new SetAutoCombatCommand(mover.Id, mover.AutoCombat);
        var refusal = session.Execute(unchanged);
        Assert.False(refusal.IsAccepted);
        Assert.True(refusal.ChangesNothing);
        session.MoveTo(A, new MapPosition(2, 0));

        var record = GameRecordSerializer.Deserialize(GameRecordSerializer.Serialize(GameReplay.Record(map, session)));
        var today = record with { Commands = [unchanged, .. record.Commands] };
        var older = today with { DigestVersion = GameStateDigest.ThirdVersion, FinalDigest = GameStateDigest.Compute(session.State, GameStateDigest.ThirdVersion) };
        return (older, today, session);
    }
}
