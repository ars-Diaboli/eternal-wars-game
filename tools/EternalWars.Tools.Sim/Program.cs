using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Tools.Sim.Commands;

namespace EternalWars.Tools.Sim;

/// <summary>
/// Headless simulator (ADR-034): drives the core through commands only, exactly like a front-end or the AI. One class per command
/// (<see cref="SimCommand.All"/>, in <c>Commands/</c>); <c>sim</c> without a command prints the usage made from them
/// (<see cref="SimCommand.Usage"/>, ADR-467), e.g. <c>sim battle haven.pikeman:20,haven.archer:10 inferno.hell-hound:12 --runs 200</c>.
/// Any command takes <c>--creatures path/to/creatures.csv</c> to use an edited creature table without rebuilding; game, maps and selftest take
/// <c>--weight Name=value</c> (repeatable) to play the adventure AI with that <see cref="AiWeights"/> weight changed. Options are strict
/// (<see cref="CommandLine"/>): an unknown option, a missing value or a bad value is an error naming it, exit code 2.
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            var (rest, creatures, weights) = TakeGlobalOptions(args);
            if (rest.Count == 0 || SimCommand.Find(rest[0]) is not { } command)
            {
                return Usage();
            }

            if (weights.Count > 0 && !command.TakesWeights)
            {
                throw new UsageException($"{command.Name}: --weight is for the commands that play the adventure AI ({string.Join(", ", SimCommand.All.Where(c => c.TakesWeights).Select(c => c.Name))}).");
            }

            var line = command.Parse(rest.Skip(1).ToList());
            var aiWeights = AiWeights.Default;
            foreach (var weight in weights)
            {
                try
                {
                    aiWeights = aiWeights.With(weight);
                }
                catch (FormatException e)
                {
                    throw new UsageException($"--weight: {e.Message}");
                }
            }

            var content = creatures is null ? ContentCatalogs.Default : new ContentCatalogs(new CreatureCatalog(CreatureTable.Parse(File.ReadAllText(creatures))));
            return command.Run(line, new SimContext(content, aiWeights, weights));
        }
        catch (UsageException e)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 2;
        }
        catch (Exception e) when (e is FormatException or InvalidOperationException or ArgumentException or KeyNotFoundException or IOException)
        {
            Console.Error.WriteLine($"error: {e.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Takes the options every command shares out of the arguments, wherever they are: <c>--creatures path</c> (once) and every
    /// <c>--weight Name=value</c>, in order. Returns the rest: the command name and its own arguments.
    /// </summary>
    internal static (List<string> Arguments, string? Creatures, List<string> Weights) TakeGlobalOptions(IReadOnlyList<string> args)
    {
        var rest = new List<string>();
        string? creatures = null;
        var weights = new List<string>();
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i] is not ("--creatures" or "--weight"))
            {
                rest.Add(args[i]);
                continue;
            }

            if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new UsageException(args[i] == "--weight" ? $"--weight needs a value (Name=value, names: {string.Join(", ", AiWeights.Names)})." : "--creatures needs a value (a creature table file).");
            }

            if (args[i] == "--weight")
            {
                weights.Add(args[++i]);
            }
            else if (creatures is null)
            {
                creatures = args[++i];
            }
            else
            {
                throw new UsageException("--creatures is given twice.");
            }
        }

        return (rest, creatures, weights);
    }

    private static int Usage()
    {
        Console.Error.WriteLine(SimCommand.Usage(AiWeights.Names));
        return 2;
    }
}
