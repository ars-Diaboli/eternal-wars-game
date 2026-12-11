using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Generation;

/// <summary>A generated map and how it was made: the attempt that gave it (0 = the seed itself) and that attempt's seed.</summary>
public sealed record GenerationResult(GeneratedMap Map, int Attempt, ulong AttemptSeed)
{
    public IReadOnlyList<string> Problems => Map.Problems;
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
    public const int Version = 26;

    /// <summary>How many seeds <see cref="GenerateBest"/> tries: the seed, then sub-seeds of it.</summary>
    public const int Attempts = 16;

    /// <summary>
    /// The map of the template at the size from the seed. <paramref name="monsters"/> is the map's monster strength (RMG-17, ADR-420), which
    /// multiplies every guard's power; normal leaves the template's guards as they are.
    /// </summary>
    public static GeneratedMap Generate(
        MapTemplate template, int size, ulong seed, LayoutStrategy strategy = LayoutStrategy.Voronoi, ContentCatalogs? content = null,
        IReadOnlyDictionary<int, string>? startTowns = null, MapMonsterStrength monsters = MapMonsterStrength.Normal)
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
            map.Problem($"Zones {from} and {to} do not touch.");
        }

        ConnectionPlacer.Place(template, map, seed);
        clock?.Stage("connections");
        SettlementPlacer.Place(template, map, seed, startTowns);
        clock?.Stage("settlements");
        RoadPlacer.Place(template, map);
        clock?.Stage("roads");
        RiverPlacer.Place(template, map, seed);
        clock?.Stage("rivers");
        ZonePaths.Lay(template, map, seed);
        clock?.Stage("free paths");
        TreasurePlacer.Place(template, map, seed);
        clock?.Stage("treasure");
        TreasurePlacer.PlaceObelisks(template, map, seed);
        clock?.Stage("obelisks");
        SignPlacer.Place(template, map, seed);
        clock?.Stage("signs");
        ZonePaths.Join(template, map);
        clock?.Stage("path joins");
        ObstacleFiller.Fill(template, map, seed);
        clock?.Stage("obstacles");
        WaterBodies.Flood(map, seed);
        clock?.Stage("water");

        // The ground's height last, from the final terrain (the passages change it), then levelled under the objects (ADR-182).
        ReliefPainter.Paint(map.Map, seed, p => layout.ZoneAt(p.X, p.Y, p.Level), map.CliffCoasts.Contains);
        ReliefShaper.Level(map.Map, map.Objects);
        clock?.Stage("relief");
        map.Fairness = MapFairness.Check(template, map);
        clock?.Stage("fairness");
        foreach (var problem in map.Fairness.Problems)
        {
            map.Problem(problem);
        }

        return map;
    }

    /// <summary>The seed of attempt <paramref name="attempt"/>: the seed itself first, then sub-seeds derived from it.</summary>
    public static ulong AttemptSeed(ulong seed, int attempt) =>
        attempt == 0 ? seed : seed ^ ((ulong)attempt * 0x9E3779B97F4A7C15UL) ^ ((ulong)attempt << 47);

    /// <summary>
    /// The first map without problems among <see cref="Attempts"/> tries (the seed, then its sub-seeds); if every one has problems, the one with
    /// the fewest (the earliest of those). Deterministic: the same inputs pick the same attempt. The seed is tried alone (most maps pass at
    /// once); the later attempts are generated side by side, two, then up to four at a time (ADR-424), and looked at in their order, so the
    /// attempt picked does not depend on how many run at once.
    /// </summary>
    public static GenerationResult GenerateBest(
        MapTemplate template, int size, ulong seed, LayoutStrategy strategy = LayoutStrategy.Voronoi, ContentCatalogs? content = null,
        IReadOnlyDictionary<int, string>? startTowns = null, MapMonsterStrength monsters = MapMonsterStrength.Normal)
    {
        GenerationResult Attempt(int attempt)
        {
            var attemptSeed = AttemptSeed(seed, attempt);
            return new GenerationResult(Generate(template, size, attemptSeed, strategy, content, startTowns, monsters), attempt, attemptSeed);
        }

        // One, then two, then up to four side by side: large maps slow each other down, so a map found at the second try costs little more,
        // and one found late much less.
        var widest = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
        GenerationResult? best = null;
        var wave = 1;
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

            for (var i = 0; i < count; i++)
            {
                failures[i]?.Throw();
                var result = results[i]!;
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
        MapMonsterStrength monsters = MapMonsterStrength.Normal)
    {
        ScenarioAssembler.CheckTeams(template, players);
        var resolved = ScenarioAssembler.ResolveTowns(players, seed);
        var generation = GenerateBest(template, size, seed, content: content, startTowns: ScenarioAssembler.StartTowns(resolved), monsters: monsters);
        return (ScenarioAssembler.Build(template, generation.Map, resolved, seed, options, maxHeroes), generation);
    }
}
