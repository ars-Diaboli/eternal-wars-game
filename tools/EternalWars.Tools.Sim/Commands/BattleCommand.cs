using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Events;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim battle &lt;army&gt; &lt;army&gt; [--runs N] [--seed S] [--spells] [--siege] [--trace]</c>: two computer heroes meet N times with different seeds
/// (casting heroes, a siege: <see cref="FightSetup"/>); prints win rate, average losses and the creatures' casts by spell (ADR-548), and with
/// <c>--trace</c> every event of the first battle.
/// </summary>
internal sealed class BattleCommand : SimCommand
{
    public override string Name => "battle";

    public override string Summary => "two computer heroes meet N times with different seeds; win rate and average losses";

    public override IReadOnlyList<string> Positionals => ["<attacker army>", "<defender army>"];

    public override IReadOnlyList<OptionSpec> Options => [OptionSpec.Number("--runs", min: 1), OptionSpec.Seed("--seed"), OptionSpec.Flag("--spells"), OptionSpec.Flag("--siege"), OptionSpec.Flag("--trace")];

    public override int Run(CommandLine line, SimContext sim) =>
        Battle(sim, sim.ParseArmy(line.Positionals[0]), sim.ParseArmy(line.Positionals[1]), line.Number("--runs", 100), line.Seed("--seed", 1),
            new FightSetup(line.Has("--spells"), line.Has("--siege")), line.Has("--trace"));

    private static int Battle(SimContext sim, Army attacker, Army defender, int runs, ulong seed, FightSetup setup, bool trace)
    {
        var wins = 0;
        var rounds = 0L;
        var losses = new Dictionary<(BattleSide, CreatureId), long>();
        var casts = new Dictionary<SpellId, long>();
        for (var run = 0; run < runs; run++)
        {
            var shown = trace && run == 0;
            var result = Fights.FightOnce(sim, attacker, defender, seed + (ulong)run, setup: setup, trace: e =>
            {
                if (e is BattleCreatureCast cast)
                {
                    casts[cast.Spell] = casts.GetValueOrDefault(cast.Spell) + 1;
                }

                if (shown)
                {
                    Console.WriteLine($"  {e}");
                }
            });
            wins += result.Ended.Winner == BattleSide.Attacker ? 1 : 0;
            rounds += result.Rounds;
            foreach (var casualty in result.Ended.Casualties)
            {
                losses[(casualty.Side, casualty.Creature)] = losses.GetValueOrDefault((casualty.Side, casualty.Creature)) + casualty.Lost;
            }
        }

        Console.WriteLine($"{runs} battles: attacker won {wins} ({100.0 * wins / runs:0.#} %), {(double)rounds / runs:0.#} rounds on average");
        foreach (var ((side, creature), lost) in losses.OrderBy(l => l.Key.Item1).ThenBy(l => l.Key.Item2))
        {
            Console.WriteLine($"  {side,-8} {creature,-28} lost {(double)lost / runs:0.##} per battle");
        }

        foreach (var (spell, count) in casts.OrderBy(c => c.Key))
        {
            Console.WriteLine($"  creature cast {spell,-21} {count} times, {(double)count / runs:0.##} per battle");
        }

        return 0;
    }
}
