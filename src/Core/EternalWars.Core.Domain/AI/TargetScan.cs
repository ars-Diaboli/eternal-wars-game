using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// One target list of <see cref="TargetValuer"/> for one hero: what its <see cref="IAiTargetValuer"/>s share, so none works it out again. The
/// hero, its owner and army power as the list began; the loose pre-filter on the power sum (<see cref="Plausible"/>; the real check is the
/// simulated fight); a tile's neutral guards (<see cref="GuardPower"/>, <see cref="GuardsPlausible"/>, <see cref="Guarded"/>, worked out once a
/// tile and game moment by the valuer); and what depends on the hero alone, worked out at the first valuer that asks and kept for the list.
/// </summary>
internal sealed class TargetScan(TargetValuer valuer, AiContext ai, Hero hero)
{
    private (bool Known, (Town Town, double Need)? Town) _gateTown;
    private long? _hillFortGain;
    private int? _factoryWants;

    public TargetValuer Valuer { get; } = valuer;

    public AiContext Ai { get; } = ai;

    public GameState State => Ai.State;

    public AiWeights Weights => Ai.Weights;

    public Hero Hero { get; } = hero;

    public PlayerId Owner { get; } = hero.Owner;

    /// <summary>The hero's army power as the list began.</summary>
    public long Power { get; } = ai.ArmyPower(hero.Army);

    /// <summary>
    /// The days of a mine's output its capture is worth: <see cref="AiWeights.MineDays"/>, or the days of income a tournament has left before
    /// its battle (ADR-366), so a mine taken in its last days is worth little against the army.
    /// </summary>
    public int IncomeDays => Math.Min(Weights.MineDays, Ai.IncomeDays);

    /// <summary>
    /// Whether an enemy of <paramref name="enemy"/> army power is worth a simulated fight: none at all, or the hero has an army and at least
    /// <see cref="AiWeights.PlausiblePercent"/> of it.
    /// </summary>
    public bool Plausible(long enemy) => enemy == 0 || (!Hero.Army.IsEmpty && Power * 100 >= enemy * Weights.PlausiblePercent);

    /// <summary>
    /// The share of its army the hero accepts to lose beating an enemy hero of <paramref name="enemy"/> army power (ADR-475): at least
    /// <see cref="AiWeights.FightLoss"/>, and up to <see cref="AiWeights.HeroTradeShare"/> of the enemy's power, as the enemy loses its whole army.
    /// </summary>
    public double HeroFightLoss(long enemy) =>
        Math.Max(Weights.FightLoss, Math.Min(1, Weights.HeroTradeShare * enemy / Math.Max(1, Power)));

    /// <summary>Whether <paramref name="visit"/> is not where the hero stands (a place it is already at is no trip).</summary>
    public bool Away(MapPosition visit) => visit != Hero.Position;

    /// <summary>The army power of the neutral guards a hero entering <paramref name="visit"/> must beat (a pickup only its Area-mode guards).</summary>
    public long GuardPower(MapPosition visit, bool pickup = false) => Valuer.GuardPower(visit, pickup);

    /// <summary>Whether the tile's guards are <see cref="Plausible"/>.</summary>
    public bool GuardsPlausible(MapPosition visit, bool pickup = false) => Plausible(Valuer.GuardPower(visit, pickup));

    /// <summary>A target behind the tile's neutral guards (if any), fought at <see cref="AiWeights.MonsterLoss"/>.</summary>
    public AiTarget Guarded(MapPosition visit, double value, bool pickup = false, bool later = false) =>
        new(visit, value, Valuer.GuardArmy(visit, pickup), MaxLoss: Weights.MonsterLoss, Later: later);

    /// <summary>A target behind <paramref name="opponent"/>, its own guard or troops, fought at <see cref="AiWeights.MonsterLoss"/>.</summary>
    public AiTarget Fight(MapPosition visit, double value, Army? opponent, bool later = false) =>
        new(visit, value, opponent, MaxLoss: Weights.MonsterLoss, Later: later);

    /// <summary>The own town a town gate would take the hero to and its need (<see cref="TargetValuer.GateTown"/>), once a list.</summary>
    public (Town Town, double Need)? GateTown => _gateTown.Known ? _gateTown.Town : (_gateTown = (true, Valuer.GateTown(Hero))).Town;

    /// <summary>What a hill fort's upgrades are worth to the hero (<see cref="TargetValuer.HillFortUpgrades"/>), once a list.</summary>
    public long HillFortGain => _hillFortGain ??= Valuer.HillFortUpgrades(Hero).Sum(u => u.Gain);

    /// <summary>The war machines the hero would buy at a factory (<see cref="TargetValuer.FactoryWants"/>), once a list.</summary>
    public int FactoryWants => _factoryWants ??= Valuer.FactoryWants(Hero).Count;
}
