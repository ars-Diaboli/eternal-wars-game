using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim generate &lt;template&gt; --out &lt;file&gt; [--size N] [--seed S] [--players N] [--monsters weak|normal|strong]
/// [--obstacles none|sparse|normal|dense]</c>: generates a map from a template and saves it as a map file, with human players in the start slots and
/// random towns (to open in the game or the editor; the smoke scenario <c>game-generated-connections</c> uses it). <c>--monsters</c> is the
/// map's monster strength (RMG-17, ADR-420; normal by default). <c>--obstacles</c> gives every zone that obstacle density instead of its own
/// (the editor's timing on a dense map, ADR-425).
/// </summary>
internal sealed class GenerateCommand : SimCommand
{
    public override string Name => "generate";

    public override string Summary => "a map generated from a template saved as a map file, human players";

    public override IReadOnlyList<string> Positionals => ["<template>"];

    public override IReadOnlyList<OptionSpec> Options =>
        [OptionSpec.Text("--out", required: true, value: "file"), OptionSpec.Number("--size", min: 1), OptionSpec.Seed("--seed"), OptionSpec.Number("--players", min: 1),
            OptionSpec.Text("--monsters", value: "weak|normal|strong"), OptionSpec.Text("--obstacles", value: "none|sparse|normal|dense")];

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
        var (state, generation) = MapGenerator.Build(loaded, size, seed, setups, new GameOptions(Seed: seed), sim.Content, monsters: monsters);
        MapSerializer.Save(MapConverter.ToDocument(state), path);
        Console.WriteLine($"{loaded.Name} at {size}, seed {seed}, {monsters.ToString().ToLowerInvariant()} monsters, attempt {generation.Attempt} -> {path}");
        generation.Problems.ToList().ForEach(p => Console.WriteLine($"  problem: {p}"));
        return generation.Problems.Count == 0 ? 0 : 1;
    }
}
