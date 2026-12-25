using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Generation;

/// <summary>What the generator does with one fairness measure of a template's maps (ADR-550).</summary>
public enum FairnessRule
{
    /// <summary>Measured and compared; an attempt whose starts differ too much fails (it is repaired first when the gap is small, ADR-551).</summary>
    Enforced,

    /// <summary>Measured and compared; a gap is reported as advisory and never fails an attempt.</summary>
    Advisory,

    /// <summary>Neither measured nor reported.</summary>
    Off,
}

/// <summary>The fairness measures of a start (<see cref="StartMeasure"/>) the check compares (ADR-117) and a template sets a rule for (ADR-550).</summary>
public enum FairnessMeasure
{
    /// <summary>The walk to the nearest mine of each resource, added up.</summary>
    MineDistance,

    /// <summary>The treasure nearer to the start than to the others.</summary>
    TreasureValue,

    /// <summary>The least guard power on the way to the nearest rival.</summary>
    GuardPower,
}

/// <summary>
/// How a template's maps are held to each fairness measure (format v12, ADR-550): enforced, advisory or off, each on its own. A template that
/// says nothing enforces every measure. Connectivity (every start reaching the others and everything placed) is always enforced, and a
/// tournament's separation stays as the tournament asks; the tolerance (<see cref="MapFairness.TolerancePercent"/> and the slacks) is the
/// map analysis's for every template.
/// </summary>
public sealed record TemplateFairness
{
    public FairnessRule Mines { get; init; } = FairnessRule.Enforced;

    public FairnessRule Treasure { get; init; } = FairnessRule.Enforced;

    public FairnessRule GuardWay { get; init; } = FairnessRule.Enforced;

    /// <summary>The rule of one measure.</summary>
    public FairnessRule Of(FairnessMeasure measure) => measure switch
    {
        FairnessMeasure.MineDistance => Mines,
        FairnessMeasure.TreasureValue => Treasure,
        _ => GuardWay,
    };

    /// <summary>These settings with one measure's rule changed.</summary>
    public TemplateFairness With(FairnessMeasure measure, FairnessRule rule) => measure switch
    {
        FairnessMeasure.MineDistance => this with { Mines = rule },
        FairnessMeasure.TreasureValue => this with { Treasure = rule },
        _ => this with { GuardWay = rule },
    };

    /// <summary>A measure's name, for the template editor's rows.</summary>
    public static string NameOf(FairnessMeasure measure) => measure switch
    {
        FairnessMeasure.MineDistance => Texts.Line("template.measure.mines"),
        FairnessMeasure.TreasureValue => Texts.Line("template.measure.treasure"),
        _ => Texts.Line("template.measure.guard-way"),
    };

    /// <summary>Whether every rule is one the format defines (a number read from a file may not be); a method, so it is not written to the file.</summary>
    public bool HasKnownRules() => Enum.IsDefined(Mines) && Enum.IsDefined(Treasure) && Enum.IsDefined(GuardWay);

    /// <summary>
    /// One sentence on the measures that are not enforced, for the new-game screen and the template editor ("Fairness: treasure advisory.");
    /// empty when every measure is enforced. Each measure's rule is a whole line of the text tables (ADR-496).
    /// </summary>
    public string Describe()
    {
        var loose = Enum.GetValues<FairnessMeasure>().Select(m => LineOf(m, Of(m))).Where(l => l.Length > 0).ToList();
        return loose.Count == 0 ? "" : Texts.Line("fairness.loose", ("rules", string.Join(", ", loose)));
    }

    /// <summary>A measure's rule as players read it, empty for an enforced one.</summary>
    private static string LineOf(FairnessMeasure measure, FairnessRule rule) => (measure, rule) switch
    {
        (_, FairnessRule.Enforced) => "",
        (FairnessMeasure.MineDistance, FairnessRule.Advisory) => Texts.Line("fairness.mines.advisory"),
        (FairnessMeasure.MineDistance, _) => Texts.Line("fairness.mines.off"),
        (FairnessMeasure.TreasureValue, FairnessRule.Advisory) => Texts.Line("fairness.treasure.advisory"),
        (FairnessMeasure.TreasureValue, _) => Texts.Line("fairness.treasure.off"),
        (_, FairnessRule.Advisory) => Texts.Line("fairness.guard-way.advisory"),
        _ => Texts.Line("fairness.guard-way.off"),
    };
}
