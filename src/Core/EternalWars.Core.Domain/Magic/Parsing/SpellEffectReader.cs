using System.Globalization;

namespace EternalWars.Core.Domain.Magic.Parsing;

/// <summary>
/// One reading of a <c>battle</c> column (<see cref="SpellEffect.Parse"/>): the words, where the reading is, and everything read so far. The kind's
/// head (<see cref="SpellEffectHeads"/>) reads first, then each further word's parser (<see cref="SpellEffectWords"/>); <see cref="Build"/> checks
/// the words go together, the kind's own through its options' reader (<see cref="SpellOptions"/>), and makes the effect.
/// </summary>
internal sealed class SpellEffectReader(string text, string[] tokens, SpellEffectKind kind)
{
    /// <summary>The whole column, for the error messages.</summary>
    public string Text { get; } = text;

    /// <summary>The kind the first word names.</summary>
    public SpellEffectKind Kind { get; } = kind;

    /// <summary>The index of the next word to read.</summary>
    public int Index { get; set; } = 1;

    /// <summary>Whether words are left to read.</summary>
    public bool More => Index < tokens.Length;

    /// <summary>The number of words, the kind's included.</summary>
    public int Count => tokens.Length;

    public int Amount { get; set; }

    public int MoveRange { get; set; }

    public DispelScope Dispels { get; set; } = DispelScope.Any;

    public SpellReach Reach { get; set; } = SpellReach.Stack;

    public int Area { get; set; }

    public SpellFilter Filter { get; set; } = SpellFilter.None;

    public SpellModifiers Modifiers { get; set; } = SpellModifiers.None;

    public int? Rounds { get; set; }

    public bool HasRounds { get; set; }

    public int Walls { get; set; }

    public int Targets { get; set; } = 1;

    public bool SpareOwn { get; set; }

    public int Splash { get; set; }

    public int Chain { get; set; }

    public bool Pierce { get; set; }

    public int Stun { get; set; }

    public int Execute { get; set; }

    public int Debt { get; set; }

    public bool Ring { get; set; }

    public bool Column { get; set; }

    public bool Lasting { get; set; }

    public bool Fallen { get; set; }

    public int LineLength { get; set; }

    public int Wide { get; set; }

    public ZoneEffect Zone { get; set; } = new();

    /// <summary>Whether a zone word was read (they are for zones only).</summary>
    public bool ZoneWords { get; set; }

    public int? Turns { get; set; }

    public int HealthLimit { get; set; }

    public bool Shadow { get; set; }

    public SpellTurnAgain Again { get; set; }

    public int Drain { get; set; }

    public bool DrainRevives { get; set; }

    public int Survives { get; set; }

    public int MartyrDefense { get; set; }

    public bool Split { get; set; }

    public bool Cures { get; set; }

    public int RevivePercent { get; set; }

    public bool Rubble { get; set; }

    public bool SparesDemons { get; set; }

    public int OwnPercent { get; set; } = 100;

    public int SapPower { get; set; }

    public int Refund { get; set; }

    /// <summary>Whether the curse's amount came from <c>hit N</c>.</summary>
    public bool Hit { get; set; }

    /// <summary>The next word; the column ending here is an error.</summary>
    public string Next() => Index < tokens.Length ? tokens[Index++] : throw new FormatException($"'{Text}' ends too early");

    /// <summary>A whole number, possibly signed.</summary>
    public static int Number(string text) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n : throw new FormatException($"'{text}' is not a whole number");

    /// <summary>Whether the column has the word.</summary>
    public bool Said(string word) => tokens.Contains(word);

    /// <summary>How many of the column's words are one of <paramref name="words"/>.</summary>
    public int CountOf(params string[] words) => tokens.Count(words.Contains);

    /// <summary>The refusal of the whole column for breaking <paramref name="rule"/>.</summary>
    public FormatException Refused(string rule) => new($"'{Text}': {rule}");

    /// <summary>The rule of <c>turns N</c>, broken by another kind's column or by a buff's or curse's.</summary>
    public const string TurnsRule = "'turns N' (at least 1) is for a buff or curse, instead of its rounds";

    /// <summary>The rule of <c>health N</c>.</summary>
    public const string HealthRule = "'health N' (at least 1) is for a 'controlled' spell";

    /// <summary>The rule of the <c>controlled</c> and <c>frenzied</c> statuses.</summary>
    public const string ControlRule = "'controlled' and 'frenzied' are for a curse on one stack";

    /// <summary>The rule of <c>drain% N</c> and <c>drain-revive</c>.</summary>
    public const string DrainRule = "'drain% N' (at least 1) and 'drain-revive' are for a damage spell aimed at a stack";

    /// <summary>The rule of <c>martyr% N</c> and <c>martyr-defense N</c>.</summary>
    public const string MartyrRule = "'martyr% N' (1 to 100) and 'martyr-defense N' are for a buff on one stack";

    /// <summary>The rule of <c>split</c>.</summary>
    public const string SplitRule = "'split' is for a 'controlled' spell with a health limit";

    /// <summary>The rule of a revive's or slay's amount.</summary>
    public const string AmountRule = "a revive or slay needs an amount of at least 1";

    /// <summary>The ranges of the percents and amounts each kind checks for its own words.</summary>
    public const string RangesRule = "revive%, refund% and own% run from 0 to 100; heal and sap-power are not negative, hit is at least 1";

    /// <summary>
    /// The words only some kinds take, in the order they are checked: a column of another kind that has them breaks the rule beside them. The
    /// kind's own options then check their values (<see cref="SpellOptions"/>).
    /// </summary>
    private static readonly (Func<SpellEffectReader, bool> Has, SpellEffectKind[] Kinds, string Rule)[] KindWords =
    [
        (r => r.Splash > 0 || r.Chain > 0 || r.Pierce || r.Stun > 0 || r.Execute > 0 || r.Debt > 0, [SpellEffectKind.Damage],
            "splash, chain, pierce, stun%, execute and debt% are for damage spells"),
        (r => r.Lasting || r.Fallen, [SpellEffectKind.Revive], "'lasting' and 'fallen' are for revives"),
        (r => r.ZoneWords || r.LineLength > 0 || r.Wide > 0, [SpellEffectKind.Zone], "'line', 'wide' and the zone words are for zones"),
        (r => r.Turns is not null, [SpellEffectKind.Buff, SpellEffectKind.Curse], TurnsRule),
        (r => r.Modifiers.Has(SpellStatus.Controlled | SpellStatus.Frenzied), [SpellEffectKind.Curse], ControlRule),
        (r => r.HealthLimit != 0, [SpellEffectKind.Curse], HealthRule),
        (r => r.Shadow || r.Again != SpellTurnAgain.None, [SpellEffectKind.Move], "'shadow', 'again' and 'again-attack' are for moves"),
        (r => r.Said("drain%") || r.DrainRevives, [SpellEffectKind.Damage], DrainRule),
        (r => r.Survives != 0, [SpellEffectKind.Copy], "'survives' is for copies"),
        (r => r.Modifiers.MartyrPercent != 0 || r.MartyrDefense != 0, [SpellEffectKind.Buff], MartyrRule),
        (r => r.Split, [SpellEffectKind.Curse], SplitRule),
    ];

    /// <summary>
    /// Checks the words read go together and makes the effect: the area, targets and sides every kind shares, then that no word another kind
    /// takes is here (<see cref="KindWords"/>), then the kind's own words (its options' reader, <see cref="SpellEffectHead.Options"/>), then
    /// the amount and the area's extras.
    /// </summary>
    public SpellEffect Build()
    {
        if (Reach == SpellReach.Area && Area < 1 && LineLength < 1)
        {
            throw Refused("an area needs a size");
        }

        if (Targets < 1 || (Targets > 1 && Reach != SpellReach.Stack))
        {
            throw Refused("'targets' needs a number of at least 1 and a stack spell");
        }

        if (SpareOwn && Reach is not (SpellReach.Area or SpellReach.All) && Chain == 0)
        {
            throw Refused("'spare-own' is for area, field and chain spells");
        }

        if (Ring && (Reach != SpellReach.Area || Column))
        {
            throw Refused("'ring' needs a square area");
        }

        foreach (var (has, kinds, rule) in KindWords)
        {
            if (has(this) && !kinds.Contains(Kind))
            {
                throw Refused(rule);
            }
        }

        var options = SpellEffectHeads.For(Kind).Options!(this);
        if (Amount < 0)
        {
            throw Refused(RangesRule);
        }

        if (Rubble && (Reach != SpellReach.Area || Column || Ring || LineLength > 0))
        {
            throw Refused("'rubble' needs a square area");
        }

        if (SparesDemons && Reach is not (SpellReach.Area or SpellReach.All))
        {
            throw Refused("'spare-own-demons' is for area and field spells");
        }

        // A zone's line (the only kind with one) is an area as high as the line, as wide as 'wide'.
        var (area, height) = LineLength > 0 ? (Math.Max(1, Wide), LineLength) : (Area, 0);
        return new SpellEffect(Kind, Amount, Reach, area, Filter, Modifiers, Rounds)
        {
            Walls = Walls,
            Targets = Targets,
            SpareOwn = SpareOwn,
            Ring = Ring,
            Column = Column,
            AreaHeight = height,
            Options = options,
        };
    }
}
