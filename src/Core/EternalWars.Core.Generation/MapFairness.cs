using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Generation;

/// <summary>
/// What one start slot has around it on a generated map (ADR-071, RMG-8; measured by <see cref="MapFairness"/>).
/// </summary>
/// <param name="Slot">The player slot.</param>
/// <param name="Zone">The start zone's id.</param>
/// <param name="MineDistance">Walking distance in tiles from the start town to the nearest mine of each resource the map has, added up.</param>
/// <param name="TreasureValue">The value of the treasure nearer to this start town than to any other (shared when two are as near).</param>
/// <param name="GuardPower">The least guard power a hero must beat to walk from the start town to the nearest rival start town.</param>
public sealed record StartMeasure(int Slot, string Zone, int MineDistance, int TreasureValue, int GuardPower);

/// <summary>
/// One team's measure off its alike group's average by more than the tolerance (ADR-117): enforced (a problem) or advisory (a note) by the
/// template's <see cref="TemplateFairness"/> (ADR-550).
/// </summary>
/// <param name="Measure">The measure.</param>
/// <param name="Team">The team as the messages name it, in the language chosen: "team 2" or a lone start zone's id in quotes.</param>
/// <param name="Slots">The team's start slots.</param>
/// <param name="Value">The team's number (its members' average distance or guard power, or their treasure added up).</param>
/// <param name="Average">The group's average.</param>
/// <param name="Allowed">How far off the average a number may be.</param>
/// <param name="Advisory">Whether the template makes the measure advisory, so the gap fails nothing.</param>
/// <param name="Teams">How many teams the group compares.</param>
/// <param name="Failing">How many of them are off on this measure.</param>
public sealed record FairnessGap(
    FairnessMeasure Measure, string Team, IReadOnlyList<int> Slots, int Value, double Average, double Allowed, bool Advisory, int Teams = 2, int Failing = 1)
{
    /// <summary>Whether the team has less than its group.</summary>
    public bool Low => Value < Average;

    /// <summary>How far beyond the allowed band the number is.</summary>
    public double Excess => Math.Abs(Value - Average) - Allowed;

    public string Message => Texts.Line(
        Measure switch
        {
            FairnessMeasure.MineDistance => Texts.Key("gen.unfair.mines"),
            FairnessMeasure.TreasureValue => Texts.Key("gen.unfair.treasure"),
            _ => Texts.Key("gen.unfair.guard-way"),
        },
        ("start", Team), ("value", Value), ("average", (long)Math.Round(Average)), ("allowed", (long)Math.Round(Allowed)));
}

/// <summary>
/// The measures of every start and what is wrong with the map: <see cref="Problems"/> (unreachable places, a tournament's parts that meet,
/// enforced measures whose starts differ too much) fail an attempt; <see cref="Advisories"/> (advisory measures' gaps, ADR-550) do not.
/// </summary>
public sealed record FairnessReport(IReadOnlyList<StartMeasure> Starts, IReadOnlyList<string> Problems)
{
    /// <summary>The gaps of the measures the template makes advisory, as messages.</summary>
    public IReadOnlyList<string> Advisories { get; init; } = [];

    /// <summary>Every gap, enforced and advisory, in the order of the messages.</summary>
    public IReadOnlyList<FairnessGap> Gaps { get; init; } = [];

    /// <summary>Whether every problem is an enforced gap (no place unreached, no tournament part met): what a repair may mend (ADR-551).</summary>
    public bool OnlyGaps => Problems.Count == Gaps.Count(g => !g.Advisory);
}

/// <summary>
/// The whole-map check of the generator (ADR-071, RMG-8, ADR-117), after every stage has run:
/// <list type="bullet">
/// <item><b>Connectivity</b>: every start town can walk to every other start town, and every town, mine and treasure item can be walked to from some
/// start town. Walking is the game's: 8 ways over passable ground around blocked object cells, through guards (they are fought), pickups, border
/// guards and garrisons, by gates and portals; any other entrance ends a way. A tournament (ADR-366) wants the opposite between the players: neither
/// start town can walk to the other or to anything in the other's part of the map (<see cref="MapTemplate.Reach"/>), and its starts have no
/// rival to measure a guarded way to. Always enforced.</item>
/// <item><b>Fairness</b>: start zones the template makes alike (the same size, towns, mines, piles, treasure and monsters) are compared by
/// <see cref="StartMeasure.MineDistance"/>, <see cref="StartMeasure.TreasureValue"/> and <see cref="StartMeasure.GuardPower"/>. Each must be within
/// <see cref="TolerancePercent"/> of the group's average, or within a small slack of it (<see cref="DistanceSlack"/> tiles, <see cref="TreasureSlack"/>
/// gold, <see cref="GuardSlack"/> power) so that small numbers do not fail on a tile or a pile. The template says per measure whether a gap is a
/// problem, an advisory note or not looked for (<see cref="MapTemplate.Fairness"/>, ADR-550); a measure turned off is not measured (0).</item>
/// </list>
/// Each problem is a generator problem: <see cref="FairnessRepairs"/> mends small gaps (ADR-551), else <see cref="MapGenerator.GenerateBest"/> tries
/// the next sub-seed and reports the best map when none passes. Distances count an orthogonal step as 1 and a diagonal one as 1.5.
/// </summary>
public static partial class MapFairness
{
    public const int TolerancePercent = Domain.Analysis.MapAnalysis.AlikePercent;

    public const int DistanceSlack = 4;

    public const int TreasureSlack = Domain.Analysis.MapAnalysis.AlikeTreasureSlack;

    public const int GuardSlack = 300;

    private const int Unreached = int.MaxValue;

    public static FairnessReport Check(MapTemplate template, GeneratedMap map)
    {
        using var buffers = new DistanceBuffers();
        return Check(template, map, out _, buffers);
    }

    // One lease per attempt. Each start owns a separate array until all repairs have finished.
    internal sealed class DistanceBuffers : IDisposable
    {
        private readonly List<int[]> _arrays = [];

        public void Prepare(int starts, int length)
        {
            while (_arrays.Count < starts)
            {
                _arrays.Add(System.Buffers.ArrayPool<int>.Shared.Rent(length));
            }
        }

        public int[] this[int start] => _arrays[start];

        public void Dispose()
        {
            foreach (var array in _arrays)
            {
                System.Buffers.ArrayPool<int>.Shared.Return(array);
            }

            _arrays.Clear();
        }
    }

    /// <summary><see cref="Check(MapTemplate, GeneratedMap)"/>, giving the walks it made for a repair to read (ADR-551).</summary>
    internal static FairnessReport Check(MapTemplate template, GeneratedMap map, out Survey survey, DistanceBuffers? buffers = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        var rules = template.Fairness;
        var creatures = map.Content.Creatures;
        var problems = new List<string>();
        var walk = new Walk(map, creatures);

        var starts = map.Towns.Where(t => t.Slot is not null).GroupBy(t => t.Slot!.Value).OrderBy(g => g.Key).Select(g => g.First()).ToList();
        // Each start's walk only reads the map, so they run side by side (ADR-537).
        var walked = new int[starts.Count][];
        buffers?.Prepare(starts.Count, walk.Nodes);
        Parallel.For(0, starts.Count, i => walked[i] = walk.Distances(starts[i].Town.VisitPosition, buffers?[i]));
        var distances = walked.ToList();
        survey = new Survey(starts, distances, walk, buffers);

        // Connectivity: start to start, and everything to some start.
        for (var i = 0; i < starts.Count; i++)
        {
            for (var j = 0; j < starts.Count; j++)
            {
                var reached = i != j && walk.At(distances[i], starts[j].Town.VisitPosition) != Unreached;
                if (i != j && !reached && !template.Tournament)
                {
                    problems.Add(Texts.Line("gen.fairness.apart", ("slot", starts[i].Slot), ("other", starts[j].Slot)));
                }
                else if (reached && template.Tournament)
                {
                    problems.Add(Texts.Line("gen.fairness.joined", ("slot", starts[i].Slot), ("other", starts[j].Slot)));
                }
            }
        }

        var places = map.Objects.Where(o => o is Town or Mine || map.TreasureValues.ContainsKey(o.Id)).ToList();
        // Obelisks and signs must be reached too, though nobody's part counts them (ADR-418, ADR-419).
        var reachable = places.Concat(map.Objects.Where(o => o.Kind is MapObjectKind.Obelisk or MapObjectKind.Sign)).ToList();
        foreach (var place in starts.Count == 0 ? [] : reachable.Where(p => distances.All(d => walk.At(d, p.VisitPosition) == Unreached)))
        {
            problems.Add(Texts.Line("gen.fairness.unreached", ("place", place.Definition.Name), ("at", place.VisitPosition)));
        }

        if (template.Tournament)
        {
            var parts = starts.Select(s => template.Reach(template.Zones[s.Zone].Id)).ToList();
            foreach (var place in places.Where(p => map.Map.Contains(p.VisitPosition)))
            {
                var zone = map.Layout.IdAt(place.VisitPosition.X, place.VisitPosition.Y, place.VisitPosition.Level);
                for (var i = 0; i < starts.Count; i++)
                {
                    if (!parts[i].Contains(zone) && walk.At(distances[i], place.VisitPosition) != Unreached)
                    {
                        problems.Add(Texts.Line("gen.fairness.other-part", ("place", place.Definition.Name), ("at", place.VisitPosition),
                            ("zone", zone), ("slot", starts[i].Slot)));
                    }
                }
            }
        }

        // The measures the template looks at (ADR-550).
        var measures = Measure(template, map, survey);

        // Teams are compared, not players: allies share what lies between them (a player without a team is a team of one). Teams compare when their
        // start zones are alike: per team the average distance and guard power, and the treasure added up.
        var teams = measures.GroupBy(m => TeamKey(template.Zone(m.Zone)!)).Select(g => (
            Name: template.Zone(g.First().Zone)!.Team is { } team ? Texts.Line("gen.team", ("team", team)) : g.Key,
            Slots: (IReadOnlyList<int>)[.. g.Select(m => m.Slot)],
            Signature: string.Join("+", g.Select(m => Signature(template.Zone(m.Zone)!)).Order(StringComparer.Ordinal)),
            Mines: (int)Math.Round(g.Average(m => m.MineDistance)),
            Treasure: g.Sum(m => m.TreasureValue),
            Guard: (int)Math.Round(g.Average(m => m.GuardPower)))).ToList();
        var gaps = new List<FairnessGap>();
        foreach (var group in teams.GroupBy(t => t.Signature).Where(g => g.Count() > 1))
        {
            var members = group.ToList();
            Compare(members, rules.Mines, FairnessMeasure.MineDistance, t => (t.Name, t.Slots), t => t.Mines, DistanceSlack, gaps);
            Compare(members, rules.Treasure, FairnessMeasure.TreasureValue, t => (t.Name, t.Slots), t => t.Treasure, TreasureSlack, gaps);
            Compare(members, rules.GuardWay, FairnessMeasure.GuardPower, t => (t.Name, t.Slots), t => t.Guard, GuardSlack, gaps);
        }

        problems.AddRange(gaps.Where(g => !g.Advisory).Select(g => g.Message));
        return new FairnessReport(measures, problems) { Gaps = gaps, Advisories = [.. gaps.Where(g => g.Advisory).Select(g => g.Message)] };
    }

    /// <summary>The walks of a check: the start towns (one a slot, in slot order), each one's walking costs and the walk itself.</summary>
    internal sealed record Survey(IReadOnlyList<GeneratedTown> Starts, IReadOnlyList<int[]> Distances, Walk Walk, DistanceBuffers? Buffers = null)
    {
        /// <summary>The cost of walking from start <paramref name="start"/> to the tile (<see cref="Unreached"/> where it cannot).</summary>
        public int At(int start, MapPosition position) => Walk.At(Distances[start], position);

        /// <summary>
        /// The weights a treasure item at <paramref name="position"/> is split between the starts by (1 / distance², ADR-117; 0 for a start that
        /// does not reach it) and their sum (0 where none reaches it): start i's share of a value v is v × weight / total.
        /// </summary>
        public (double[] Weights, double Total) Shares(MapPosition position)
        {
            var weights = new double[Distances.Count];
            var total = 0.0;
            for (var i = 0; i < weights.Length; i++)
            {
                var d = Walk.At(Distances[i], position);
                var distance = (double)Math.Max(d, 2);
                weights[i] = d == Unreached ? 0 : 1.0 / (distance * distance);
                total += weights[i];
            }

            return (weights, total);
        }

        /// <summary>The walking cost from start <paramref name="start"/> to the nearest of the mines (0 when none is reached).</summary>
        public int NearestMine(int start, IEnumerable<Mine> mines) =>
            mines.Select(m => At(start, m.VisitPosition)).Where(d => d != Unreached).DefaultIfEmpty(0).Min();
    }

    /// <summary>Each start's measures, 0 for a measure the template turns off.</summary>
    private static List<StartMeasure> Measure(MapTemplate template, GeneratedMap map, Survey survey)
    {
        var rules = template.Fairness;
        var starts = survey.Starts;
        var mines = map.Objects.OfType<Mine>().ToList();
        var resources = mines.Select(m => m.Resource).Distinct().Order().ToList();
        var treasure = new double[starts.Count];
        foreach (var item in rules.Treasure == FairnessRule.Off ? [] : map.Objects.Where(o => map.TreasureValues.ContainsKey(o.Id)))
        {
            // Shared by closeness (1 / distance²): an item half-way between two starts counts half for each, one in a start zone almost wholly for it.
            var (weights, total) = survey.Shares(item.VisitPosition);
            for (var i = 0; i < starts.Count && total > 0; i++)
            {
                treasure[i] += map.TreasureValues[item.Id] * weights[i] / total;
            }
        }

        // The least guard to a rival, each start's on its own (they only read the map).
        var guards = new int[starts.Count];
        if (rules.GuardWay != FairnessRule.Off)
        {
            Parallel.For(0, starts.Count, i =>
            {
                var rivals = Rivals(template, starts, i);
                guards[i] = rivals.Count == 0 ? 0 : survey.Walk.LeastGuard(starts[i].Town.VisitPosition, rivals);
            });
        }

        var measures = new List<StartMeasure>();
        for (var i = 0; i < starts.Count; i++)
        {
            var slot = starts[i].Slot!.Value;
            var zone = template.Zones[starts[i].Zone];
            var mineDistance = 0L;
            foreach (var resource in rules.Mines == FairnessRule.Off ? [] : resources)
            {
                mineDistance += survey.NearestMine(i, mines.Where(m => m.Resource == resource));
            }

            measures.Add(new StartMeasure(slot, zone.Id, (int)(mineDistance / 2), (int)Math.Round(treasure[i]), guards[i]));
        }

        return measures;
    }

    /// <summary>The start towns a start's guard way may end at: the other starts' that are not its allies (none in a tournament).</summary>
    internal static List<MapPosition> Rivals(MapTemplate template, IReadOnlyList<GeneratedTown> starts, int start)
    {
        var zone = template.Zones[starts[start].Zone];
        return template.Tournament
            ? []
            : [.. starts.Where((s, j) => j != start && !Allies(template, zone, template.Zones[s.Zone])).Select(s => s.Town.VisitPosition)];
    }

    /// <summary>The groups of alike teams (two teams or more), each team as its starts' indices: what the check compares (ADR-117).</summary>
    internal static List<List<int[]>> Groups(MapTemplate template, IReadOnlyList<GeneratedTown> starts) =>
    [
        .. Enumerable.Range(0, starts.Count)
            .GroupBy(i => TeamKey(template.Zones[starts[i].Zone]))
            .Select(g => (Members: g.ToArray(), Signature: string.Join("+", g.Select(i => Signature(template.Zones[starts[i].Zone])).Order(StringComparer.Ordinal))))
            .GroupBy(t => t.Signature)
            .Where(g => g.Count() > 1)
            .Select(g => g.Select(t => t.Members).ToList()),
    ];

    /// <summary>What a start's team is told apart by, in every language: its number, or for a start without a team its zone (a team of one).</summary>
    private static string TeamKey(TemplateZone zone) => zone.Team is { } team ? $"team {team}" : $"'{zone.Id}'";

    /// <summary>How far, added up, the teams' numbers lie beyond the band the check allows around their average (0 when every one is inside).</summary>
    internal static double Excess(IReadOnlyList<int> values, int slack)
    {
        var average = values.Average(v => (double)v);
        var allowed = Math.Max(average * TolerancePercent / 100, slack);
        return values.Sum(v => Math.Max(0, Math.Abs(v - average) - allowed));
    }

    private static bool Allies(MapTemplate template, TemplateZone a, TemplateZone b) => a.Team is { } team && b.Team == team;

    /// <summary>What makes two start zones alike: the template gives them the same.</summary>
    private static string Signature(TemplateZone zone) =>
        $"{zone.Size}|{zone.Level}|{zone.PlayerTowns}|{zone.NeutralTowns}|{string.Join(",", zone.Mines.Where(m => m.Value > 0).OrderBy(m => m.Key).Select(m => $"{m.Key}{m.Value}"))}"
        + $"|{zone.ExtraPiles}|{string.Join(",", zone.Treasure.Select(t => $"{t.MinValue}-{t.MaxValue}x{t.Count}d{t.Density}"))}|{zone.Monsters}|{zone.Obelisks}";

    private static void Compare<T>(
        List<T> members, FairnessRule rule, FairnessMeasure measure, Func<T, (string Name, IReadOnlyList<int> Slots)> team, Func<T, int> value, int slack, List<FairnessGap> gaps)
    {
        if (rule == FairnessRule.Off)
        {
            return;
        }

        var average = members.Average(m => (double)value(m));
        var allowed = Math.Max(average * TolerancePercent / 100, slack);
        var failing = members.Where(m => Math.Abs(value(m) - average) > allowed).ToList();
        foreach (var member in failing)
        {
            var (name, slots) = team(member);
            gaps.Add(new FairnessGap(measure, name, slots, value(member), average, allowed, rule == FairnessRule.Advisory, members.Count, failing.Count));
        }
    }
}
