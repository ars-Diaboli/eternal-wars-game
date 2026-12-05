using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Game;

/// <summary>What the end-of-game graphs show (ADR-490).</summary>
public enum ChronicleMetric
{
    /// <summary>The fight value of the player's creatures (<see cref="WeekRecord.Army"/>).</summary>
    Army,

    /// <summary>The player's gold.</summary>
    Gold,

    /// <summary>The flagged objects the player owns.</summary>
    Territory,
}

/// <summary>One player's line on an end-of-game graph: the value at each standing taken, by game day.</summary>
/// <param name="Player">Whose line it is.</param>
/// <param name="Points">The day and the value of each standing, in order.</param>
public sealed record ChronicleLine(PlayerId Player, IReadOnlyList<ChronicleLine.Point> Points)
{
    /// <summary>A standing's day and value.</summary>
    public readonly record struct Point(int Day, long Value);

    /// <summary>The line's last value (0 with no standing).</summary>
    public long Last => Points.Count > 0 ? Points[^1].Value : 0;
}

/// <summary>
/// An end-of-game graph (ADR-490): each player's line for one <see cref="ChronicleMetric"/> over the game, read from
/// <see cref="GameState.Chronicle"/>, with the axes' ends: the days from the first standing to the last, and a round ceiling over the highest
/// value. Engine-free; the result screen draws it.
/// </summary>
public sealed record ChronicleSeries(ChronicleMetric Metric, IReadOnlyList<ChronicleLine> Lines, int FirstDay, int LastDay, long Ceiling)
{
    /// <summary>The graph of <paramref name="metric"/> for every player of <paramref name="state"/>, in the players' order.</summary>
    public static ChronicleSeries Of(GameState state, ChronicleMetric metric)
    {
        var lines = state.Players
            .Select(p => new ChronicleLine(p.Id, state.Chronicle.Of(p.Id).Weeks.Select(w => new ChronicleLine.Point(w.Day, ValueOf(w, metric))).ToList()))
            .ToList();
        var days = lines.SelectMany(l => l.Points).Select(p => p.Day).DefaultIfEmpty(1).ToList();
        var highest = lines.SelectMany(l => l.Points).Select(p => p.Value).DefaultIfEmpty(0).Max();
        return new ChronicleSeries(metric, lines, days.Min(), Math.Max(days.Max(), days.Min() + 1), NiceCeiling(highest));
    }

    /// <summary>The value a standing has for <paramref name="metric"/>.</summary>
    public static long ValueOf(WeekRecord week, ChronicleMetric metric) => metric switch
    {
        ChronicleMetric.Army => week.Army,
        ChronicleMetric.Gold => week.Gold,
        ChronicleMetric.Territory => week.Territory,
        _ => 0,
    };

    /// <summary>The graph's title, in the language chosen (ADR-496).</summary>
    public static string Title(ChronicleMetric metric) => Texts.Line(TitleKey(metric));

    /// <summary>The key of the graph's title.</summary>
    public static string TitleKey(ChronicleMetric metric) => metric switch
    {
        ChronicleMetric.Army => Texts.Key("chronicle.army"),
        ChronicleMetric.Gold => Texts.Key("chronicle.gold"),
        _ => Texts.Key("chronicle.territory"),
    };

    /// <summary>The smallest of 1, 2, 5, 10, 20, 50, … that is at least <paramref name="highest"/> (1 for nothing), the value axis's top.</summary>
    public static long NiceCeiling(long highest)
    {
        long step = 1;
        while (true)
        {
            foreach (var k in new long[] { 1, 2, 5 })
            {
                if (k * step >= highest)
                {
                    return k * step;
                }
            }

            step *= 10;
        }
    }

    /// <summary>Where <paramref name="day"/> lies along the day axis, 0 at the first day and 1 at the last.</summary>
    public float X(int day) => (day - FirstDay) / (float)(LastDay - FirstDay);

    /// <summary>Where <paramref name="value"/> lies up the value axis, 0 at nothing and 1 at the ceiling.</summary>
    public float Y(long value) => Ceiling <= 0 ? 0f : Math.Clamp(value / (float)Ceiling, 0f, 1f);
}
