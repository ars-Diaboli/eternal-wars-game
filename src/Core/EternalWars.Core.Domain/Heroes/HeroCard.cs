using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>
/// The adventure map's card of the selected hero (ADR-309): portrait, level, name and the four primary stats with their bonuses; three
/// bars (movement, mana, experience towards the next level); the next level's numbers as the hero screen gives them
/// (<see cref="ExperienceToNext"/>); morale and luck as the hero's own totals, as its information window shows them (the army's effect is the
/// battle's); the army strip's
/// <see cref="Army.SlotCount"/> slots, empty ones null. A snapshot: build a new one when the hero changes.
/// </summary>
public sealed record HeroCard(
    HeroId Hero,
    string Name,
    Common.HeroTypeId? Portrait,
    int Level,
    int Attack,
    int Defense,
    int SpellPower,
    int Knowledge,
    Gauge Movement,
    Gauge Mana,
    Gauge Experience,
    Gauge? NextLevel,
    int Morale,
    int Luck,
    IReadOnlyList<CreatureStack?> Slots)
{
    /// <summary>A portrait switches the open hero screen to another active hero of the current player.</summary>
    public static bool CanSwitchTo(GameState state, HeroId current, HeroId target) =>
        current != target && state.MapHero(target)?.Owner == state.CurrentPlayer.Id;

    public static HeroCard Of(Hero hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        return new HeroCard(
            hero.Id,
            hero.Name,
            hero.PortraitHero,
            hero.Level,
            hero.TotalAttack,
            hero.TotalDefense,
            hero.TotalSpellPower,
            hero.TotalKnowledge,
            new Gauge(hero.MovementPoints, hero.MaxMovementPoints),
            new Gauge(hero.Mana, hero.MaxMana),
            ExperienceOf(hero),
            ExperienceToNext(hero),
            hero.TotalMorale,
            hero.TotalLuck,
            [.. hero.Army.Slots]);
    }

    /// <summary>
    /// The card's note when <paramref name="owner"/> may have only one hero: "Hero 1/1", and why in its hover text (a tournament's one hero,
    /// ADR-366, which a tavern replaces only once it has fallen; else the map's limit, ADR-068). Null when the player may have more.
    /// </summary>
    public static (string Text, string Why)? Limit(GameState state, PlayerId owner)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.HeroLimit(owner) != 1)
        {
            return null;
        }

        return (Texts.Line("hero.limit.one-of-one"), state.Rules.Tournament
            ? Texts.Line("hero.limit.tournament")
            : Texts.Line("hero.limit.one-a-player"));
    }

    /// <summary>Morale or luck as the card shows it beside its icon: "+2", "0", "−1" (a minus sign, not a hyphen).</summary>
    public static string Signed(int value) => value switch
    {
        > 0 => $"+{value}",
        < 0 => $"−{-value}",
        _ => "0",
    };

    /// <summary>
    /// The experience gained within the hero's shown <see cref="Hero.Level"/>, out of what that level spans: empty at its start, and short
    /// of full by <see cref="TrainingRules.ExperienceToNextLevel"/>. Full while level-ups wait to be chosen, and at the table's last level.
    /// </summary>
    public static Gauge ExperienceOf(Hero hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        var start = ExperienceTable.For(hero.Level);
        var span = ExperienceTable.For(hero.Level + 1) - start;
        return span <= 0 ? new Gauge(1, 1) : new Gauge(Math.Clamp(hero.Experience - start, 0, span), span);
    }

    /// <summary>
    /// The hero screen's experience bar (ADR-461): all the hero's experience out of what the next level needs ("0/1000" at level 1); null at
    /// the table's last level, where only the experience is shown.
    /// </summary>
    public static Gauge? ExperienceToNext(Hero hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        var next = ExperienceTable.For(hero.Level + 1);
        return next <= ExperienceTable.For(hero.Level) ? null : new Gauge(Math.Min(hero.Experience, next), next);
    }

    /// <summary>
    /// The hero's preferred creature (ADR-048) and what its line gets in the hero's battles, for the hero screen (ADR-461): "Preferred creature:
    /// Pikeman and Halberdier: +2 Attack, +2 Defense, +1 speed in battle". Null for a hero without one (made on a map).
    /// </summary>
    public static (CreatureId Creature, string Text)? Preferred(GameState state, Hero hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        if (hero.PreferredCreature is not { } line || !state.Creatures.TryGet(line, out var creature))
        {
            return null;
        }

        var names = creature.UpgradesTo is { } upgrade && state.Creatures.TryGet(upgrade, out var upgraded)
            ? Texts.Line("card.and", ("first", creature.Name), ("second", upgraded.Name))
            : creature.Name;
        return (creature.Id, Texts.Line("hero.preferred-creature", ("creatures", names), ("attack", SkillEffects.PreferredAttack),
            ("defense", SkillEffects.PreferredDefense), ("speed", SkillEffects.PreferredSpeed)));
    }
}

/// <summary>One of the hero card's bars: <see cref="Value"/> out of <see cref="Max"/>.</summary>
public readonly record struct Gauge(int Value, int Max)
{
    /// <summary>How full the bar is, 0 to 1: a value above the maximum (extra movement, a Mana Vortex) fills it; no maximum leaves it empty.</summary>
    public double Fraction => Max <= 0 ? 0 : Math.Clamp((double)Value / Max, 0, 1);
}
