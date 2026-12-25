using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Generation;

/// <summary>A generated map and how it was made: the attempt that gave it (0 = the seed itself) and that attempt's seed.</summary>
public sealed record GenerationResult(GeneratedMap Map, int Attempt, ulong AttemptSeed)
{
    public IReadOnlyList<string> Problems => Map.Problems;

    /// <summary>The gaps in the measures the template makes advisory (ADR-550): shown with the map, never a reason to try again.</summary>
    public IReadOnlyList<string> Advisories => Map.Advisories;

    /// <summary>What the fairness repairs changed on the map kept (ADR-551).</summary>
    public IReadOnlyList<string> Repairs => Map.Repairs;
}

/// <summary>
/// The generator's entry point (ADR-064): runs the stages in order on one seed. <see cref="Generate"/> makes the map (layout, terrain, connections,
/// towns and mines, roads, free paths, treasure, the scenery that fills the rest, its ponds and lakes as water, the ground's height); <see cref="GenerateBest"/> retries on problems (RMG-5); <see cref="Build"/> also assembles the scenario for the
/// players set up at game start, whose towns are an input so their start zones are painted native (RMG-7). Every stage takes its tables (objects,
/// terrain, creatures, artifacts, heroes, buildings) from the <see cref="ContentCatalogs"/> it is given, the built-in tables when left out.
/// </summary>
public static class MapGenerator
{
    /// <summary>
    /// Bumped whenever a change makes a template, size, players and seed give another map; saved with generated games and shown with the seed, so a
    /// shared seed from another version can be warned about.
    /// </summary>
    public const int Version = 40;

    /// <summary>How many seeds <see cref="GenerateBest"/> tries: the seed, then sub-seeds of it.</summary>
    public const int Attempts = 16;

    /// <summary>
    /// The map of the template at the size from the seed. <paramref name="monsters"/> is the map's monster strength (RMG-17, ADR-420), which
    /// multiplies every guard's power; normal leaves the template's guards as they are.
    /// </summary>
    public static GeneratedMap Generate(
        MapTemplate template, int size, ulong seed, LayoutStrategy strategy = LayoutStrategy.Voronoi, ContentCatalogs? content = null,
        IReadOnlyDictionary<int, string>? startTowns = null, MapMonsterStrength monsters = MapMonsterStrength.Normal) =>
        Make(template, size, seed, strategy, content, startTowns, monsters, stop: null)!;

    /// <summary>
    /// <see cref="Generate"/>, which gives up between two stages once <paramref name="stop"/> says so (an earlier attempt of
    /// <see cref="GenerateBest"/> passed, so this one cannot be picked): null then. The stages and their draws are those of
    /// <see cref="Generate"/> up to there.
    /// </summary>
    private static GeneratedMap? Make(
        MapTemplate template, int size, ulong seed, LayoutStrategy strategy, ContentCatalogs? content, IReadOnlyDictionary<int, string>? startTowns,
        MapMonsterStrength monsters, Func<bool>? stop)
    {
        ArgumentNullException.ThrowIfNull(template);
        content ??= ContentCatalogs.Default;
        var clock = GenerationProfile.Start(seed);
        var layout = ZoneLayouter.Layout(template, size, seed, strategy, content);
        clock?.Stage("layout");
        var terrain = TerrainPainter.Paint(template, layout, seed, startTowns, content);
        var map = GeneratedMap.From(terrain, content);
        clock?.Stage("terrain");
        map.Monsters = monsters;
        var present = ConnectionPlacer.Present(template, seed);
        foreach (var (from, to) in layout.UnmetConnections.Where(u => template.Connections.Where((c, i) => present[i]).Any(c => (c.From, c.To) == u || (c.To, c.From) == u)))
        {
            map.Problem(Texts.Line("gen.zones-apart", ("from", from), ("to", to)));
        }

        // Each stage in turn, timed when a profile collects; false once the attempt is to stop.
        bool Run(string stage, Action work)
        {
            work();
            clock?.Stage(stage, map);
            return stop?.Invoke() != true;
        }

        if (!(Run("connections", () => ConnectionPlacer.Place(template, map, seed))
              && Run("settlements", () => SettlementPlacer.Place(template, map, seed, startTowns))
              && Run("roads", () => RoadPlacer.Place(template, map))
              && Run("rivers", () => RiverPlacer.Place(template, map, seed))
              && Run("free paths", () => ZonePaths.Lay(template, map, seed))
              && Run("treasure", () => TreasurePlacer.Place(template, map, seed))
              && Run("obelisks", () => TreasurePlacer.PlaceObelisks(template, map, seed))
              && Run("signs", () => SignPlacer.Place(template, map, seed))
              && Run("path joins", () => ZonePaths.Join(template, map))
              && Run("obstacles", () => ObstacleFiller.Fill(template, map, seed))
              && Run("water", () => WaterBodies.Flood(map, seed))))
        {
            return null;
        }

        // The ground's height last, from the final terrain (the passages change it), then levelled under the objects (ADR-182).
        ReliefPainter.Paint(map, seed);
        ReliefShaper.Level(map.Map, map.Objects);
        clock?.Stage("relief", map);
        // Run on the attempt worker so parallel attempts never wait on queued pool work.
        using var buffers = new MapFairness.DistanceBuffers();
        var report = MapFairness.Check(template, map, out var walks, buffers);

        // Small gaps are mended before the attempt would be thrown away (ADR-551), after the relief, which reads the objects; a repair changes no
        // tile. Not when a stage left a problem of its own, which fails the attempt anyway, nor once an earlier attempt has passed.
        if (map.Problems.Count == 0 && FairnessRepairs.Mendable(template, report))
        {
            if (stop?.Invoke() == true)
            {
                return null;
            }

            report = FairnessRepairs.Mend(template, map, report, walks);
        }

        map.Fairness = report;
        foreach (var problem in report.Problems)
        {
            map.Problem(problem);
        }

        foreach (var note in report.Advisories)
        {
            map.Advise(note);
        }

        clock?.Stage("fairness", map);

        return map;
    }

    /// <summary>The seed of attempt <paramref name="attempt"/>: the seed itself first, then sub-seeds derived from it.</summary>
    public static ulong AttemptSeed(ulong seed, int attempt) =>
        attempt == 0 ? seed : seed ^ ((ulong)attempt * 0x9E3779B97F4A7C15UL) ^ ((ulong)attempt << 47);

    /// <summary>
    /// The first map without problems among <see cref="Attempts"/> tries (the seed, then its sub-seeds); if every one has problems, the one with
    /// the fewest (the earliest of those). Deterministic: the same inputs pick the same attempt. The attempts are generated side by side in
    /// waves, two, then up to four at a time (ADR-424, ADR-537; one at a time on a machine of two or three processors), and looked at in their
    /// order, so the attempt picked does not depend on how many run at once. An attempt gives up between two stages once an earlier one of its
    /// wave has passed, as it can no longer be picked.
    /// </summary>
    public static GenerationResult GenerateBest(
        MapTemplate template, int size, ulong seed, LayoutStrategy strategy = LayoutStrategy.Voronoi, ContentCatalogs? content = null,
        IReadOnlyDictionary<int, string>? startTowns = null, MapMonsterStrength monsters = MapMonsterStrength.Normal) =>
        TryAttempts(template, size, seed, strategy, content, startTowns, monsters, CancellationToken.None);

    private static GenerationResult TryAttempts(MapTemplate template, int size, ulong seed, LayoutStrategy strategy, ContentCatalogs? content,
        IReadOnlyDictionary<int, string>? startTowns, MapMonsterStrength monsters, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        // The earliest attempt of the wave that passed so far.
        var passed = int.MaxValue;
        GenerationResult? Attempt(int attempt)
        {
            cancel.ThrowIfCancellationRequested();
            var attemptSeed = AttemptSeed(seed, attempt);
            if (Make(template, size, attemptSeed, strategy, content, startTowns, monsters, () => cancel.IsCancellationRequested || Volatile.Read(ref passed) < attempt) is not { } map)
            {
                return null;
            }

            if (map.Problems.Count == 0)
            {
                var known = Volatile.Read(ref passed);
                while (known > attempt)
                {
                    var seen = Interlocked.CompareExchange(ref passed, attempt, known);
                    if (seen == known)
                    {
                        break;
                    }

                    known = seen;
                }
            }

            return new GenerationResult(map, attempt, attemptSeed);
        }

        // Two, then up to four side by side: most maps pass at once, and the second attempt beside the first costs little on a machine with
        // processors to spare, while it saves a whole attempt's time when the first fails (a quarter of the seeds); later waves find a late map
        // much sooner.
        var widest = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
        GenerationResult? best = null;
        var wave = Math.Min(2, widest);
        for (var next = 0; next < Attempts; wave = Math.Min(widest, wave * 2))
        {
            var count = Math.Min(wave, Attempts - next);
            var results = new GenerationResult?[count];
            var failures = new System.Runtime.ExceptionServices.ExceptionDispatchInfo?[count];
            var first = next;
            if (count == 1)
            {
                results[0] = Attempt(first);
            }
            else
            {
                // Each attempt keeps what it threw: they are looked at in their order, as one after another would meet them.
                Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = count }, i =>
                {
                    try
                    {
                        results[i] = Attempt(first + i);
                    }
                    catch (Exception e)
                    {
                        failures[i] = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e);
                    }
                });
            }

            cancel.ThrowIfCancellationRequested();
            for (var i = 0; i < count; i++)
            {
                failures[i]?.Throw();

                // Only an attempt after one that passed gives up, and that one is returned first.
                var result = results[i] ?? throw new InvalidOperationException($"Attempt {first + i} gave up with no earlier attempt passed.");
                if (result.Problems.Count == 0)
                {
                    return result;
                }

                if (best is null || result.Problems.Count < best.Problems.Count)
                {
                    best = result;
                }
            }

            next += count;
        }

        return best!;
    }

    /// <summary>
    /// Resolves "Random" towns, generates the best map for the players' towns and assembles the scenario. The problems of the map used (if every
    /// attempt had some) are in the result for the new-game screen to show. <paramref name="maxHeroes"/> overrides the template's hero limit;
    /// <paramref name="monsters"/> is the map's monster strength (ADR-420).
    /// </summary>
    public static (GameState State, GenerationResult Generation) Build(
        MapTemplate template, int size, ulong seed, IReadOnlyList<PlayerSetup> players, GameOptions? options = null, ContentCatalogs? content = null, int? maxHeroes = null,
        MapMonsterStrength monsters = MapMonsterStrength.Normal) =>
        BuildScenario(template, size, seed, players, options, content, maxHeroes, monsters, CancellationToken.None);

    internal static (GameState State, GenerationResult Generation) BuildScenario(MapTemplate template, int size, ulong seed,
        IReadOnlyList<PlayerSetup> players, GameOptions? options, ContentCatalogs? content, int? maxHeroes, MapMonsterStrength monsters, CancellationToken cancel)
    {
        ScenarioAssembler.CheckTeams(template, players);
        var resolved = ScenarioAssembler.ResolveTowns(players, seed);
        var generation = TryAttempts(template, size, seed, LayoutStrategy.Voronoi, content, ScenarioAssembler.StartTowns(resolved), monsters, cancel);
        cancel.ThrowIfCancellationRequested();
        return (ScenarioAssembler.Build(template, generation.Map, resolved, seed, options, maxHeroes), generation);
    }
}
