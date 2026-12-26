using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Game;

/// <summary>The result from this computer's perspective (ADR-681). A remote winner's score never headlines a local defeat.</summary>
public sealed record ResultSummary(string Result, string Players, string Metric, string Detail, IReadOnlyList<GameScore> Scores)
{
    public static ResultSummary Of(GameState state, GameOutcome outcome, Func<PlayerId, bool>? playsHere = null)
    {
        var here = state.Players.Where(p => p.IsHuman && (playsHere?.Invoke(p.Id) ?? true)).ToList();
        var wonHere = here.Any(p => outcome.Won(p.Id));
        var scores = ScoreRules.Scores(state);
        var winners = string.Join(", ", outcome.Winners.Select(w => Texts.Shown(state.GetPlayer(w).Name)));
        var result = Texts.Line(!outcome.HasWinner ? "result.draw"
            : wonHere ? "result.victory"
            : here.Count > 0 ? "result.defeat" : "result.game-over");
        var players = wonHere || (here.Count == 0 && outcome.HasWinner)
            ? winners : string.Join(", ", here.Count > 0 ? here.Select(p => Texts.Shown(p.Name)) : state.Players.Select(p => Texts.Shown(p.Name)));
        var metric = wonHere && scores.Count > 0
            ? Texts.Line("result.points", ("points", scores[0].Score))
            : Texts.Line("result.end-day", ("day", outcome.Date.AbsoluteDay));
        var details = new List<string> { Texts.Shown(state.Map.Name), outcome.Reason.Text };
        if (state.DecidingBattle?.Summary is { } battle)
        {
            details.Add(battle.Text);
        }

        if (outcome.HasWinner && !wonHere && here.Count > 0)
        {
            details.Add(Texts.Line("result.winners", ("names", winners)));
        }

        if (state.Rules.Tournament)
        {
            details.Add(Texts.Line("result.day.tournament", ("day", outcome.Date.AbsoluteDay), ("date", outcome.Date),
                ("length", TournamentRules.Length(TournamentRules.Days(state.Options)))));
        }
        else if (wonHere && scores.Count > 0)
        {
            details.Add(Texts.Line("result.day", ("day", outcome.Date.AbsoluteDay), ("date", outcome.Date)));
        }

        return new(result, players, metric, string.Join("   ·   ", details), scores);
    }

    /// <summary>The player's rank and the settings that determined the score.</summary>
    public static string Describe(GameState state, GameScore score)
    {
        var title = state.Creatures.TryGet(score.Title, out var creature) ? creature.Name : score.Title;
        var timer = score.TurnTimerMinutes is { } minutes ? Texts.Line("result.score.timer", ("minutes", minutes)) : string.Empty;
        return Texts.Line("result.score", ("player", state.GetPlayer(score.Player).Name), ("score", score.Score), ("title", title),
            ("day", score.Days), ("difficulty", score.Difficulty), ("timer", timer));
    }
}
