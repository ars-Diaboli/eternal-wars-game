using System.Globalization;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim density &lt;template|all&gt; [--size N] [--seeds N] [--seed S] [--markdown]</c>: how full a template's maps are (<see cref="MapDensity"/>),
/// per zone and for the whole map, averaged over N maps (default 20) from seed S up, generated as the template editor's batch generates them
/// (ADR-274) at the template's middle size or <c>--size</c>. <c>all</c> runs every shipped template. <c>--markdown</c> prints the tables as
/// Markdown rows, for the density plan's baseline. Each zone's means off the density target (<see cref="DensityTarget"/>, ADR-422) are listed
/// under its table; the command fails when a shipped template has one.
/// </summary>
internal sealed class DensityCommand : SimCommand
{
    public override string Name => "density";

    public override string Summary => "per zone of a template (or all): fillable and scenery share, objects, guards, the walk to an object";

    public override IReadOnlyList<string> Positionals => ["<template>"];

    public override IReadOnlyList<OptionSpec> Options =>
        [OptionSpec.Number("--size", min: 1), OptionSpec.Number("--seeds", min: 1), OptionSpec.Seed("--seed"), OptionSpec.Flag("--markdown")];

    public override int Run(CommandLine line, SimContext sim)
    {
        var name = line.Positionals[0];
        var templates = name == "all" ? BuiltInTemplates.All : [SimContext.LoadTemplate(name)];
        var (seeds, first, markdown) = (line.Number("--seeds", TemplateBatch.DefaultCount), line.Seed("--seed", 1), line.Has("--markdown"));
        if (seeds > TemplateBatch.MaxCount)
        {
            throw new UsageException($"density: --seeds is at most {TemplateBatch.MaxCount}.");
        }

        // Everything checked before the first map, so a bad template or size does not stop the run half-way.
        foreach (var template in templates)
        {
            if (TemplateValidator.Validate(template, sim.Content).FirstOrDefault(i => i.Severity == IssueSeverity.Error) is { } error)
            {
                throw new FormatException($"{template.Name}: invalid template: {error.Message}");
            }

            if (!template.Sizes.Contains(Size(line, template)))
            {
                throw new UsageException($"density: {template.Name} has the sizes {string.Join(", ", template.Sizes)}.");
            }
        }

        var missed = 0;
        foreach (var template in templates)
        {
            var size = Size(line, template);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var maps = new IReadOnlyList<ZoneDensity>[seeds];
            Parallel.For(0, seeds, new ParallelOptions { MaxDegreeOfParallelism = TemplateBatch.DefaultParallel }, i =>
            {
                maps[i] = MapDensity.Measure(TemplateBatch.Generate(template, size, unchecked(first + (ulong)i), sim.Content).Generation.Map);
            });
            var zones = MapDensity.SpreadAndTotal(maps);
            Print(template, size, first, seeds, zones, markdown, clock.ElapsedMilliseconds / seeds);
            var misses = DensityTarget.Check(template, zones);
            misses.ToList().ForEach(m => Console.WriteLine($"  off the target: {m}"));
            missed += BuiltInTemplates.All.Any(t => ReferenceEquals(t, template)) ? misses.Count : 0;
        }

        return missed == 0 ? 0 : 1;
    }

    private static int Size(CommandLine line, MapTemplate template) => line.Number("--size", template.Sizes[template.Sizes.Count / 2]);

    private static void Print(MapTemplate template, int size, ulong first, int seeds, IReadOnlyList<ZoneDensitySpread> zones, bool markdown, long msPerMap)
    {
        Console.WriteLine($"{template.Name} {size}×{size}: {seeds} maps from seed {first}, generator version {MapGenerator.Version}, means ({msPerMap} ms a map)");
        string[] header = ["Zone", "Type", "Obstacles", "Tiles", "Fillable", "Scenery", "Pieces", "Objects", "Per 100", "Obelisks", "Guards", "Per 100", "Walk"];
        var rows = zones.Select((z, row) =>
        {
            var zone = row == zones.Count - 1 ? null : template.Zone(z.Zone); // the whole map last
            return new[]
            {
                z.Zone, zone is null ? "" : Type(zone.Type), zone?.Obstacles.ToString().ToLowerInvariant() ?? "", Number(z.Tiles.Mean, "0"),
                Number(z.FillableShare.Mean, "0") + " %", Number(z.SceneryShare.Mean, "0.0") + " %", Number(z.SceneryPieces.Mean, "0"),
                Number(z.Objects.Mean, "0.#"), Number(z.ObjectsPer100.Mean, "0.00"), Number(z.Obelisks.Mean, "0.#"), Number(z.Guards.Mean, "0.#"),
                Number(z.GuardsPer100.Mean, "0.00"), z.WalkMaps == 0 ? "-" : Number(z.MeanWalk.Mean, "0.0"),
            };
        }).ToList();
        if (markdown)
        {
            Console.WriteLine($"| {string.Join(" | ", header)} |");
            Console.WriteLine($"|{string.Concat(header.Select(_ => "---|"))}");
            rows.ForEach(r => Console.WriteLine($"| {string.Join(" | ", r)} |"));
            return;
        }

        var widths = header.Select((h, c) => rows.Select(r => r[c].Length).Append(h.Length).Max()).ToArray();
        string Line(string[] cells) => string.Join("  ", cells.Select((t, c) => c < 3 ? t.PadRight(widths[c]) : t.PadLeft(widths[c]))).TrimEnd();
        Console.WriteLine(Line(header));
        rows.ForEach(r => Console.WriteLine(Line(r)));
    }

    private static string Type(ZoneType type) => type switch
    {
        ZoneType.PlayerStart => "start",
        ZoneType.AiStart => "ai start",
        _ => type.ToString().ToLowerInvariant(),
    };

    private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
}
