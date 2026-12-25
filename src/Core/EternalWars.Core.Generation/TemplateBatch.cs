using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Generation;

/// <summary>
/// One map of a <see cref="TemplateBatch"/> and its checks, as <c>sim maps</c> makes them (ADR-274): the generator's problems (when every
/// attempt had some), whether the seed gives the same map twice, the rival start towns a player cannot walk to, and the map validator's
/// errors; with the fairness measures of every start (<see cref="StartMeasure"/>), the density of every zone (<see cref="MapDensity"/>) and the
/// map, to preview or open.
/// </summary>
public sealed record BatchMap(
    ulong Seed,
    EditorMap Map,
    bool SameTwice,
    IReadOnlyList<string> Unreachable,
    IReadOnlyList<string> MapErrors,
    IReadOnlyList<ZoneDensity> Density)
    : SeedReport(Seed, Map.Generation.Attempt, SameTwice, Unreachable, MapErrors, Density, Map.Problems,
        Map.Generation.Map.Fairness?.Starts ?? [], Map.Generation.Advisories, Map.Generation.Repairs)
{
    /// <summary>Copy only the numbers and messages. A gallery must not retain this map through a base reference.</summary>
    public SeedReport Report() => new(Seed, Attempt, SameTwice, Unreachable, MapErrors, Density, Problems, Starts, Advisories, Repairs);
}

/// <summary>One seed's checks without the generated map or its scenario.</summary>
public record SeedReport(
    ulong Seed,
    int Attempt,
    bool SameTwice,
    IReadOnlyList<string> Unreachable,
    IReadOnlyList<string> MapErrors,
    IReadOnlyList<ZoneDensity> Density,
    IReadOnlyList<string> Problems,
    IReadOnlyList<StartMeasure> Starts,
    IReadOnlyList<string> Advisories,
    IReadOnlyList<string> Repairs)
{
    /// <summary>Every check passed.</summary>
    public bool Passed => Problems.Count == 0 && SameTwice && Unreachable.Count == 0 && MapErrors.Count == 0;

    /// <summary>What failed, one line each; empty when the map passed.</summary>
    public IReadOnlyList<string> Failures =>
    [
        .. Problems.Select(p => Texts.Line("gen.failure.generator", ("problem", p))),
        .. SameTwice ? [] : new[] { Texts.Line("gen.failure.two-maps") },
        .. Unreachable,
        .. MapErrors.Select(e => Texts.Line("gen.failure.validator", ("problem", e))),
    ];

    /// <summary>
    /// How far apart the starts are on one measure: the largest less the smallest, in percent of their mean (0 with fewer than two starts or a
    /// mean of 0).
    /// </summary>
    public double Imbalance(FairnessMeasure measure)
    {
        var values = Starts.Select(s => (double)TemplateBatch.Value(s, measure)).ToList();
        if (values.Count < 2 || values.Average() is var mean && mean <= 0)
        {
            return 0;
        }

        return (values.Max() - values.Min()) * 100 / mean;
    }
}

/// <summary>A number of the batch over its maps: the smallest, the mean and the largest.</summary>
public readonly record struct Spread(double Min, double Mean, double Max)
{
    public static Spread Of(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? default : new Spread(list.Min(), list.Average(), list.Max());
    }
}

/// <summary>
/// A batch's numbers: how many maps passed, and the spread over the maps of the attempts, of each measure's imbalance and of each zone's
/// density (the whole map last, as <see cref="MapDensity.MapName"/>).
/// </summary>
public sealed record BatchSummary(
    int Maps, int Passed, Spread Attempts, IReadOnlyDictionary<FairnessMeasure, Spread> Imbalance, IReadOnlyList<ZoneDensitySpread> Density)
{
    /// <summary>How many maps the fairness repairs changed (ADR-551).</summary>
    public int Repaired { get; init; }

    /// <summary>How many maps carry advisory notes (ADR-550).</summary>
    public int Advised { get; init; }
}

/// <summary>
/// "Generate many" in the template editor (ADR-274): the template generated at one size for N seeds (<see cref="DefaultCount"/>, from a first
/// seed up), every slot a player and towns drawn as the preview generates them (<see cref="Generate"/>), each map checked like <c>sim maps</c>
/// checks one (<see cref="Check"/>, without the AI's play). Off the main thread, at most a given number of maps at once, cancellable; the maps
/// come back in seed order and each one is the map a single run of its seed makes.
/// </summary>
public static class TemplateBatch
{
    public const int DefaultCount = 20;

    /// <summary>The most maps a batch runs, so a typo does not start a thousand.</summary>
    public const int MaxCount = 200;

    /// <summary>How many maps run at once by default: half the processors, so the editor stays responsive.</summary>
    public static int DefaultParallel => Math.Max(1, Environment.ProcessorCount / 2);

    /// <summary>
    /// The map the template editor generates (its preview and its batch): every start slot a player, towns drawn from the seed. Throws
    /// <see cref="ArgumentException"/> for a template with errors or a size it does not have (<see cref="EditorMapGenerator.Generate"/>).
    /// </summary>
    public static EditorMap Generate(MapTemplate template, int size, ulong seed, ContentCatalogs? content = null) =>
        GeneratePreview(template, size, seed, content, CancellationToken.None);

    /// <summary>A preview that stops between generation stages when superseded.</summary>
    public static EditorMap GeneratePreview(MapTemplate template, int size, ulong seed, ContentCatalogs? content, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(template);
        cancel.ThrowIfCancellationRequested();
        return EditorMapGenerator.Scenario(template, size, seed, template.MaxPlayers, new Dictionary<int, string>(), content, null, null, MapMonsterStrength.Normal, cancel);
    }

    /// <summary>One seed's map and its checks: generated twice to see that it comes out the same.</summary>
    public static BatchMap Check(MapTemplate template, int size, ulong seed, ContentCatalogs? content = null) =>
        CheckSeed(template, size, seed, content, CancellationToken.None);

    private static BatchMap CheckSeed(MapTemplate template, int size, ulong seed, ContentCatalogs? content, CancellationToken cancel)
    {
        var map = GeneratePreview(template, size, seed, content, cancel);
        var again = GeneratePreview(template, size, seed, content, cancel);
        var state = map.Scenario;
        var unreachable = state.Rules.Tournament
            ? [] // a tournament's players never reach each other (ADR-366); MapFairness checks they stay apart
            : MapConnectivity.UnreachableRivalTowns(state)
            .Select(u => Texts.Line("gen.failure.unreachable",
                ("player", u.Player.Name), ("other", state.GetPlayer(u.Town.Owner!.Value).Name), ("at", u.Town.VisitPosition)))
            .ToList();
        var errors = map.Issues.Where(i => i.Severity == IssueSeverity.Error).Select(i => i.Message).ToList();
        return new BatchMap(
            seed, map, GameStateDigest.Compute(state) == GameStateDigest.Compute(again.Scenario), unreachable, errors, MapDensity.Measure(map.Generation.Map));
    }

    /// <summary>The seeds of a batch: <paramref name="count"/> from <paramref name="first"/> up (wrapping past the largest).</summary>
    public static IReadOnlyList<ulong> Seeds(ulong first, int count) =>
        [.. Enumerable.Range(0, count).Select(i => unchecked(first + (ulong)i))];

    /// <summary>
    /// Checks the template at <paramref name="size"/> for <paramref name="count"/> seeds from <paramref name="first"/>, at most
    /// <paramref name="parallel"/> at once (<see cref="DefaultParallel"/> when null), off the calling thread. <paramref name="done"/> hears of
    /// each map as it is checked, on a worker thread, in any order. Cancelling stops starting maps and throws
    /// <see cref="OperationCanceledException"/>. Refuses a template with errors or a size it does not have up front (<see cref="ArgumentException"/>).
    /// </summary>
    public static Task<IReadOnlyList<BatchMap>> RunAsync(
        MapTemplate template,
        int size,
        ulong first,
        int count = DefaultCount,
        ContentCatalogs? content = null,
        int? parallel = null,
        Action<BatchMap>? done = null,
        CancellationToken cancel = default) =>
        SelectAsync(template, size, first, count, content, parallel, map =>
        {
            done?.Invoke(map);
            return map;
        }, cancel);

    /// <summary>Project each map on its worker. Only the selected results accumulate over a large batch.</summary>
    public static async Task<IReadOnlyList<T>> SelectAsync<T>(
        MapTemplate template, int size, ulong first, int count, ContentCatalogs? content, int? parallel,
        Func<BatchMap, T> select, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, MaxCount);
        var workers = parallel ?? DefaultParallel;
        ArgumentOutOfRangeException.ThrowIfLessThan(workers, 1, nameof(parallel));
        content ??= ContentCatalogs.Default;
        if (TemplateValidator.Validate(template, content).FirstOrDefault(i => i.Severity == IssueSeverity.Error) is { } error)
        {
            throw new ArgumentException($"The template has errors: {error.Message}", nameof(template));
        }

        if (!template.Sizes.Contains(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, $"{template.Name} supports the sizes {string.Join(", ", template.Sizes)}.");
        }

        var seeds = Seeds(first, count);
        var maps = new T[count];
        var options = new ParallelOptions { MaxDegreeOfParallelism = workers, CancellationToken = cancel };
        await Parallel.ForEachAsync(Enumerable.Range(0, count), options, (i, token) =>
        {
            token.ThrowIfCancellationRequested();
            maps[i] = select(CheckSeed(template, size, seeds[i], content, token));
            return ValueTask.CompletedTask;
        }).ConfigureAwait(false);
        return maps;
    }

    /// <summary>A start's number on a measure.</summary>
    public static int Value(StartMeasure start, FairnessMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(start);
        return measure switch
        {
            FairnessMeasure.MineDistance => start.MineDistance,
            FairnessMeasure.TreasureValue => start.TreasureValue,
            FairnessMeasure.GuardPower => start.GuardPower,
            _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, null),
        };
    }

    /// <summary>The batch's numbers over the maps checked so far.</summary>
    public static BatchSummary Summarize(IReadOnlyCollection<SeedReport> maps)
    {
        ArgumentNullException.ThrowIfNull(maps);
        return new BatchSummary(
            maps.Count,
            maps.Count(m => m.Passed),
            Spread.Of(maps.Select(m => (double)m.Attempt)),
            Enum.GetValues<FairnessMeasure>().ToDictionary(m => m, m => Spread.Of(maps.Select(b => b.Imbalance(m)))),
            MapDensity.SpreadAndTotal([.. maps.Select(m => m.Density)]))
        {
            Repaired = maps.Count(m => m.Repairs.Count > 0),
            Advised = maps.Count(m => m.Advisories.Count > 0),
        };
    }
}
