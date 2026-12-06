namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// One command of the sim (<c>sim &lt;name&gt; ...</c>): its positionals and options, checked strictly by <see cref="CommandLine"/> before it runs.
/// Returns the process exit code: 0 when everything checked out, 1 when something failed.
/// </summary>
internal abstract class SimCommand
{
    /// <summary>The word after <c>sim</c>.</summary>
    public abstract string Name { get; }

    /// <summary>What it does, in one line, for the usage text (<see cref="Usage"/>).</summary>
    public abstract string Summary { get; }

    /// <summary>The positional arguments, all required, as <c>&lt;name&gt;</c> for messages.</summary>
    public virtual IReadOnlyList<string> Positionals => [];

    /// <summary>The options it takes, besides <c>--creatures</c> (every command takes that).</summary>
    public virtual IReadOnlyList<OptionSpec> Options => [];

    /// <summary>The command takes <c>--weight Name=value</c> (it plays the adventure AI).</summary>
    public virtual bool TakesWeights => false;

    /// <summary>Checks <paramref name="args"/> (after the command name, global options taken out) against <see cref="Positionals"/> and <see cref="Options"/>.</summary>
    public CommandLine Parse(IReadOnlyList<string> args) => CommandLine.Parse(Name, args, Positionals, Options);

    public abstract int Run(CommandLine line, SimContext sim);

    /// <summary>Every command, by name.</summary>
    public static IReadOnlyList<SimCommand> All { get; } =
    [
        new BattleCommand(), new RecordCommand(), new ReplayCommand(), new PlayGameCommand(), new MapsCommand(), new TownsCommand(), new AiCommand(),
        new CreaturesCommand(), new LinesCommand(), new LayoutCommand(), new GenerateCommand(), new ExportCommand(), new FairnessCommand(), new DensityCommand(), new BalanceCommand(),
        new WorthCommand(),
        new SelfTestCommand(),
    ];

    public static SimCommand? Find(string name) => All.FirstOrDefault(c => c.Name == name);

    /// <summary>How to call it: the name, the positionals and every option (<see cref="OptionSpec.Synopsis"/>).</summary>
    public string Synopsis => string.Join(" ", [Name, .. Positionals, .. Options.Select(o => o.Synopsis)]);

    /// <summary>
    /// The usage text, made from <see cref="All"/> (ADR-467): each command's <see cref="Synopsis"/> and <see cref="Summary"/>, then the options every
    /// command shares, so no command or option can be left out of it.
    /// </summary>
    public static string Usage(IEnumerable<string> weightNames) =>
        string.Join(Environment.NewLine,
        [
            "usage: sim <command> [arguments]",
            .. All.SelectMany(c => (string[])[$"  {c.Synopsis}", $"      {c.Summary}"]),
            "options of every command:",
            "  --creatures <table.csv>  uses that creature table without rebuilding",
            $"  --weight Name=value ...  ({string.Join(", ", All.Where(c => c.TakesWeights).Select(c => c.Name))}) plays the adventure AI with that weight changed: "
            + string.Join(", ", weightNames),
            "army = creature:count[,creature:count...], e.g. haven.pikeman:20,haven.archer:10",
        ]);
}
