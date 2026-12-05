using System.Globalization;
using System.Text;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Sim;

/// <summary>One game of a balance run (ADR-495): the map seed and the faction in each seat (the first seat moves first).</summary>
internal sealed record BalanceGame(int Index, ulong Seed, string First, string Second)
{
    public string FactionIn(int seat) => seat == 0 ? First : Second;
}

/// <summary>
/// How a balance game ended: the winning seat (null for none: unfinished at the day limit, a draw, or an error), the day, each seat's
/// standing at the end (<see cref="ChronicleService.StandingOf"/>), the AI's refused commands, and the error that stopped it, if any.
/// </summary>
internal sealed record BalanceResult(BalanceGame Game, int? Winner, int Day, bool Finished, IReadOnlyList<WeekRecord> End, int Refused, string? Error = null)
{
    /// <summary>The seat ahead in an undecided game: its army at least <see cref="Balance.AheadRatio"/> times the other's; null for none.</summary>
    public int? Ahead =>
        Winner is not null || End.Count < 2 ? null
        : End[0].Army >= Balance.AheadRatio * Math.Max(1, End[1].Army) ? 0
        : End[1].Army >= Balance.AheadRatio * Math.Max(1, End[0].Army) ? 1
        : null;
}

/// <summary>
/// Automated AI-vs-AI balance runs (ADR-495): every ordered pairing of the factions asked for (each from both seats), on maps generated from a
/// template, the adventure AI playing both seats through <c>session.Execute</c> only, to the end or a day limit; then win rates per faction
/// and per seat with 95 % intervals, the faction-against-faction table, and the games' lengths. Each game is deterministic by its seed and
/// factions, so a run repeats exactly and its games can be played side by side.
/// </summary>
internal static class Balance
{
    /// <summary>An undecided game counts as one seat being ahead when its army is this many times the other's.</summary>
    public const double AheadRatio = 1.5;

    /// <summary>
    /// The games: for each of <paramref name="seeds"/> seeds from <paramref name="firstSeed"/>, every ordered pairing of
    /// <paramref name="factions"/> (a faction against itself only with <paramref name="mirrors"/>). One seed's pairings share its map seed.
    /// </summary>
    public static IReadOnlyList<BalanceGame> Schedule(IReadOnlyList<string> factions, int seeds, ulong firstSeed, bool mirrors)
    {
        var games = new List<BalanceGame>();
        for (var s = 0; s < seeds; s++)
        {
            foreach (var first in factions)
            {
                foreach (var second in factions.Where(f => mirrors || f != first))
                {
                    games.Add(new BalanceGame(games.Count, firstSeed + (ulong)s, first, second));
                }
            }
        }

        return games;
    }

    /// <summary>Plays <paramref name="game"/> on a map generated from <paramref name="template"/> at <paramref name="size"/>, up to <paramref name="days"/>.</summary>
    public static BalanceResult Play(SimContext sim, MapTemplate template, int size, BalanceGame game, int days)
    {
        try
        {
            var setups = new[] { new PlayerSetup(0, Name(game.First), IsHuman: false, game.First), new PlayerSetup(1, Name(game.Second), IsHuman: false, game.Second) };
            var (state, _) = MapGenerator.Build(template, size, game.Seed, setups, new GameOptions(Seed: game.Seed), sim.Content);
            var (session, ai) = SimGames.PlayAiGame(sim, new SimGame(MapConverter.ToDocument(state), state), days);
            var players = session.State.Players.Select(p => p.Id).ToList();
            var outcome = session.State.Outcome;
            int? winner = outcome is { HasWinner: true } && outcome.Winners.Count == 1 ? players.IndexOf(outcome.Winners[0]) : null;
            return new BalanceResult(
                game, winner, session.State.IsOver ? session.State.Date.AbsoluteDay : Math.Min(session.State.Date.AbsoluteDay, days), session.State.IsOver, players.Select(p => ChronicleService.StandingOf(session.State, p)).ToList(), ai.Refused);
        }
        catch (InvalidOperationException e)
        {
            return new BalanceResult(game, null, 0, false, [], 0, e.Message);
        }
    }

    /// <summary>A faction id's short name for the tables: <c>swamp-bestiary</c> → <c>Swamp-bestiary</c>.</summary>
    public static string Name(string faction) => char.ToUpperInvariant(faction[0]) + faction[1..];

    /// <summary>The 95 % Wilson interval of <paramref name="wins"/> out of <paramref name="games"/>, as shares; (0, 1) for none.</summary>
    public static (double Low, double High) Interval(int wins, int games)
    {
        if (games == 0)
        {
            return (0, 1);
        }

        const double z = 1.96;
        var p = (double)wins / games;
        var denominator = 1 + (z * z / games);
        var centre = (p + (z * z / (2 * games))) / denominator;
        var half = z * Math.Sqrt((p * (1 - p) / games) + (z * z / (4.0 * games * games))) / denominator;
        return (Math.Max(0, centre - half), Math.Min(1, centre + half));
    }

    /// <summary>The report of <paramref name="results"/>: per faction, per seat, faction against faction, lengths; factions listed in <paramref name="factions"/>' order.</summary>
    public static string Report(IReadOnlyList<BalanceResult> results, IReadOnlyList<string> factions)
    {
        var text = new StringBuilder();
        var played = results.Where(r => r.Error is null).ToList();
        text.AppendLine(CultureInfo.InvariantCulture, $"{played.Count} games, {played.Count(r => r.Winner is not null)} won, {played.Count(r => r.Winner is null)} undecided (ahead: army ≥ {AheadRatio}× the other's at the end), {results.Count - played.Count} stopped by an error");
        text.AppendLine();
        text.AppendLine("faction            games   won  lost  undec  ahead  behind   win %   95 % interval   mean win day");
        foreach (var faction in factions)
        {
            var mine = played.Where(r => r.Game.First == faction || r.Game.Second == faction).ToList();
            int Seat(BalanceResult r) => r.Game.First == faction ? 0 : 1;
            var mirrors = mine.Where(r => r.Game.First == r.Game.Second).ToList();
            var others = mine.Except(mirrors).ToList();
            var won = others.Count(r => r.Winner == Seat(r));
            var lost = others.Count(r => r.Winner is { } w && w != Seat(r));
            var undecided = others.Count(r => r.Winner is null);
            var ahead = others.Count(r => r.Ahead == Seat(r));
            var behind = others.Count(r => r.Ahead is { } a && a != Seat(r));
            var (low, high) = Interval(won, won + lost);
            var days = others.Where(r => r.Winner == Seat(r)).Select(r => r.Day).DefaultIfEmpty().Average();
            var flag = won + lost > 0 && (low > 0.5 || high < 0.5) ? (low > 0.5 ? "  strong" : "  weak") : "";
            text.AppendLine(CultureInfo.InvariantCulture,
                $"{Name(faction),-18} {others.Count,5} {won,5} {lost,5} {undecided,6} {ahead,6} {behind,7} {Percent(won, won + lost),7}   {low * 100,5:0}–{high * 100,3:0} %   {(won > 0 ? days.ToString("0", CultureInfo.InvariantCulture) : "-"),12}{flag}");
        }

        var decided = played.Where(r => r.Winner is not null && r.Game.First != r.Game.Second).ToList();
        var firstWins = decided.Count(r => r.Winner == 0);
        var (seatLow, seatHigh) = Interval(firstWins, decided.Count);
        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"first seat won {firstWins} of {decided.Count} decided games ({Percent(firstWins, decided.Count)} %, 95 % {seatLow * 100:0}–{seatHigh * 100:0} %)");

        text.AppendLine();
        text.AppendLine("row faction's wins against the column faction, of the decided games between them (both seats)");
        text.AppendLine("".PadRight(16) + string.Concat(factions.Select(f => Name(f)[..Math.Min(7, f.Length)].PadLeft(9))));
        foreach (var row in factions)
        {
            var line = new StringBuilder(Name(row).PadRight(16));
            foreach (var column in factions)
            {
                var between = decided.Where(r => (r.Game.First == row && r.Game.Second == column) || (r.Game.First == column && r.Game.Second == row)).ToList();
                var wins = between.Count(r => r.Game.FactionIn(r.Winner!.Value) == row);
                line.Append((row == column ? "·" : between.Count == 0 ? "-" : $"{wins}/{between.Count}").PadLeft(9));
            }

            text.AppendLine(line.ToString());
        }

        var lengths = played.Where(r => r.Finished).Select(r => r.Day).Order().ToList();
        text.AppendLine();
        text.AppendLine(lengths.Count == 0 ? "no game finished" : $"finished games' length: shortest day {lengths[0]}, median {lengths[lengths.Count / 2]}, longest {lengths[^1]}");
        var refused = played.Sum(r => r.Refused);
        if (refused > 0)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"the AI's refused commands: {refused}");
        }

        foreach (var failed in results.Where(r => r.Error is not null))
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"error in game {failed.Game.Index + 1} ({failed.Game.First} vs {failed.Game.Second}, seed {failed.Game.Seed}): {failed.Error}");
        }

        return text.ToString();
    }

    /// <summary>The games as CSV, a row each: seed, factions, winner, day, each seat's army, gold, territory and towns at the end.</summary>
    public static string Csv(IReadOnlyList<BalanceResult> results)
    {
        var text = new StringBuilder("game,seed,first,second,winner,day,finished,first_army,second_army,first_gold,second_gold,first_territory,second_territory,first_towns,second_towns,refused,error\n");
        foreach (var r in results)
        {
            WeekRecord? Seat(int i) => r.End.Count > i ? r.End[i] : null;
            var (a, b) = (Seat(0), Seat(1));
            text.Append(CultureInfo.InvariantCulture,
                $"{r.Game.Index + 1},{r.Game.Seed},{r.Game.First},{r.Game.Second},{(r.Winner is { } w ? r.Game.FactionIn(w) : "")},{r.Day},{r.Finished},{a?.Army},{b?.Army},{a?.Gold},{b?.Gold},{a?.Territory},{b?.Territory},{a?.Towns},{b?.Towns},{r.Refused},\"{r.Error?.Replace("\"", "'", StringComparison.Ordinal)}\"\n");
        }

        return text.ToString();
    }

    private static string Percent(int part, int whole) => whole == 0 ? "-" : (100.0 * part / whole).ToString("0", CultureInfo.InvariantCulture);
}
