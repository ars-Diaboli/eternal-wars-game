using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim generate &lt;template&gt; --out &lt;file&gt; [--size N] [--seed S] [--players N] [--monsters weak|normal|strong]
/// [--obstacles none|sparse|normal|dense] [--profile] [--max-seconds N]</c>: generates a map from a template and saves it as a map file, with human players in the start slots and
/// random towns (to open in the game or the editor; the smoke scenario <c>game-generated-connections</c> uses it). <c>--monsters</c> is the
/// map's monster strength (RMG-17, ADR-420; normal by default). <c>--obstacles</c> gives every zone that obstacle density instead of its own
/// (the editor's timing on a dense map, ADR-425). <c>--profile</c> prints how long each stage took in every attempt
/// (<see cref="GenerationProfile"/>); <c>--max-seconds</c> fails the run (exit code 1) when generating took longer: a wide limit for CI
/// (ADR-521), the times being the machine's.
/// </summary>
internal sealed class GenerateCommand : SimCommand
{
    public override string Name => "generate";

    public override string Summary => "a map generated from a template saved as a map file, human players";

    public override IReadOnlyList<string> Positionals => ["<template>"];

    public override IReadOnlyList<OptionSpec> Options =>
        [OptionSpec.Text("--out", required: true, value: "file"), OptionSpec.Number("--size", min: 1), OptionSpec.Seed("--seed"), OptionSpec.Number("--players", min: 1),
            OptionSpec.Text("--monsters", value: "weak|normal|strong"), OptionSpec.Text("--obstacles", value: "none|sparse|normal|dense"),
            OptionSpec.Flag("--profile"), OptionSpec.Number("--max-seconds", min: 1)];

    public override int Run(CommandLine line, SimContext sim)
    {
        var loaded = SimContext.LoadTemplate(line.Positionals[0]);
        var path = line.Text("--out")!;
        var size = line.Number("--size", loaded.Sizes[0]);
        var seed = line.Seed("--seed", 1);
        var players = line.Number("--players", loaded.MaxPlayers);
        var text = line.Text("--monsters") ?? nameof(MapMonsterStrength.Normal);
        if (text.Any(char.IsDigit) || !Enum.TryParse<MapMonsterStrength>(text, ignoreCase: true, out var monsters) || !Enum.IsDefined(monsters))
        {
            Console.Error.WriteLine($"--monsters is weak, normal or strong, not '{text}'.");
            return 2;
        }

        var obstaclesText = line.Text("--obstacles");
        if (obstaclesText is not null)
        {
            if (obstaclesText.Any(char.IsDigit) || !Enum.TryParse<ObstacleDensity>(obstaclesText, ignoreCase: true, out var obstacles) || !Enum.IsDefined(obstacles))
            {
                Console.Error.WriteLine($"--obstacles is none, sparse, normal or dense, not '{obstaclesText}'.");
                return 2;
            }

            loaded = loaded with { Zones = loaded.Zones.Select(z => z with { Obstacles = obstacles }).ToList() };
        }

        var setups = Enumerable.Range(0, players).Select(slot => new PlayerSetup(slot, $"Player {slot + 1}", IsHuman: true, PlayerSetup.RandomTown)).ToList();
        (GameState State, GenerationResult Generation) built = default!;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var profile = GenerationProfile.Collect(() => built = MapGenerator.Build(loaded, size, seed, setups, new GameOptions(Seed: seed), sim.Content, monsters: monsters));
        var took = System.Diagnostics.Stopwatch.GetElapsedTime(started);
        var (state, generation) = (built.State!, built.Generation!);
        MapSerializer.Save(MapConverter.ToDocument(state), path);
        Console.WriteLine($"{loaded.Name} at {size}, seed {seed}, {monsters.ToString().ToLowerInvariant()} monsters, attempt {generation.Attempt}, {took.TotalSeconds:0.0} s -> {path}");
        generation.Problems.ToList().ForEach(p => Console.WriteLine($"  problem: {p}"));
        if (line.Has("--profile"))
        {
            Describe(profile, seed).ForEach(Console.WriteLine);
        }

        var slow = line.Has("--max-seconds") && took.TotalSeconds > line.Number("--max-seconds", 0);
        if (slow)
        {
            Console.WriteLine($"  too slow: {took.TotalSeconds:0.0} s, the limit is {line.Number("--max-seconds", 0)}");
        }

        return generation.Problems.Count == 0 && !slow ? 0 : 1;
    }

    /// <summary>
    /// A line per stage with its time in each attempt made (milliseconds), the attempts in their order (attempts side by side slow each other);
    /// then each attempt's problems under the stage that met them.
    /// </summary>
    private static List<string> Describe(GenerationProfile profile, ulong seed)
    {
        var attempts = Enumerable.Range(0, MapGenerator.Attempts)
            .Select(a => (Attempt: a, Stages: profile.Stages.Where(s => s.AttemptSeed == MapGenerator.AttemptSeed(seed, a)).ToList()))
            .Where(a => a.Stages.Count > 0)
            .ToList();
        var lines = new List<string> { $"  profile (ms): {"stage",-12}{string.Concat(attempts.Select(a => $"{"attempt " + a.Attempt,11}"))}" };
        foreach (var stage in attempts.SelectMany(a => a.Stages.Select(s => s.Stage)).Distinct())
        {
            lines.Add($"                {stage,-12}{string.Concat(attempts.Select(a => $"{a.Stages.Where(s => s.Stage == stage).Sum(s => s.Time.TotalMilliseconds),11:0}"))}");
        }

        lines.Add($"                {"all",-12}{string.Concat(attempts.Select(a => $"{a.Stages.Sum(s => s.Time.TotalMilliseconds),11:0}"))}");
        foreach (var (attempt, stages) in attempts)
        {
            var gaveUp = stages[^1].Stage == "fairness" ? "" : $"gave up after {stages[^1].Stage}, an earlier attempt having passed";
            if (stages.Any(s => s.Problems.Count > 0))
            {
                lines.Add($"  attempt {attempt}'s problems, by the stage that met them{(gaveUp.Length > 0 ? $" ({gaveUp})" : "")}:");
                lines.AddRange(stages.SelectMany(s => s.Problems.Select(p => $"    {s.Stage}: {p}")));
            }
            else if (gaveUp.Length > 0)
            {
                lines.Add($"  attempt {attempt} {gaveUp}");
            }
        }

        return lines;
    }
}
