namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// The share of its damage a shot keeps after the penalties that fall on the shot itself (ADR-553), as a fraction: the ranged penalty
/// (distance and cover, less Marksmanship; ADR-070, ADR-072) as (8 − penalty)/8, times 1/2 for a shot into or out of Darkness (ADR-149). These
/// are the two multipliers <see cref="DamageCalculator"/> applies to a shot alone; the stacks' own numbers (attack against defense, skills,
/// spells, luck) are the status bar's estimate's (ADR-314). Always in lowest terms, the denominator at most <see cref="MaxDenominator"/>.
/// The battle's shoot cursor shows it beside the pointer while it is below one (1/2, 7/8, 3/16).
/// </summary>
/// <param name="Numerator">The fraction's top: never more than <paramref name="Denominator"/>.</param>
/// <param name="Denominator">The fraction's bottom: 1 to <see cref="MaxDenominator"/>.</param>
public readonly record struct ShotFactor(int Numerator, int Denominator)
{
    /// <summary>
    /// The largest denominator shown: eighths times Darkness's half. A finer fraction (none today) is rounded to the nearest sixteenth, never
    /// to nothing.
    /// </summary>
    public const int MaxDenominator = 16;

    /// <summary>A shot that keeps all its damage.</summary>
    public static ShotFactor Whole => new(1, 1);

    /// <summary>Whether the shot loses some of its damage: the cursor shows the fraction only then.</summary>
    public bool IsPenalty => Numerator < Denominator;

    /// <summary><paramref name="numerator"/>/<paramref name="denominator"/> in lowest terms, the denominator capped at <see cref="MaxDenominator"/>.</summary>
    public static ShotFactor Of(int numerator, int denominator)
    {
        if (denominator <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(denominator), denominator, "A fraction needs a positive denominator.");
        }

        numerator = Math.Clamp(numerator, 0, denominator);
        if (denominator / Gcd(numerator, denominator) > MaxDenominator)
        {
            var rounded = (int)Math.Round((double)numerator * MaxDenominator / denominator, MidpointRounding.AwayFromZero);
            (numerator, denominator) = (numerator > 0 ? Math.Max(1, rounded) : 0, MaxDenominator);
        }

        var gcd = Gcd(numerator, denominator);
        return new ShotFactor(numerator / gcd, denominator / gcd);
    }

    /// <summary>The factor of a shot with <paramref name="penaltyEighths"/> of ranged penalty, halved again when <paramref name="dimmed"/> by Darkness.</summary>
    public static ShotFactor FromPenalty(int penaltyEighths, bool dimmed) =>
        Of(8 - Math.Clamp(penaltyEighths, 0, 8), dimmed ? 16 : 8);

    /// <summary>
    /// The factor of <paramref name="shooter"/>'s shot at <paramref name="target"/> as the battle stands, from the same rules the shot uses
    /// (<see cref="BattleGrid.CanShoot"/>, <see cref="BattleZones.DimsShot"/>); null when it cannot shoot the target.
    /// </summary>
    public static ShotFactor? For(BattleState battle, BattleUnit shooter, BattleUnit target) =>
        BattleGrid.CanShoot(battle, shooter, target, out var penalty)
            ? FromPenalty(penalty, battle.Zones.Count > 0 && BattleZones.DimsShot(battle, shooter, target))
            : null;

    /// <summary>The fraction as the cursor shows it: "1/2", "7/8", "1/1".</summary>
    public override string ToString() =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Numerator}/{Denominator}");

    private static int Gcd(int a, int b)
    {
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }

        return Math.Max(1, a);
    }
}
