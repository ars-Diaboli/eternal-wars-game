using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>A number the hero screen breaks down into its sources (ADR-407).</summary>
public enum HeroStat
{
    Attack,
    Defense,
    SpellPower,
    Knowledge,
    Morale,
    Luck,

    /// <summary>The daily movement allowance (<see cref="MovementAllowance.Daily(GameState, Hero)"/>), in movement points.</summary>
    Movement,

    /// <summary>The scouting radius (<see cref="Hero.ScoutingRadius"/>), in tiles.</summary>
    Scouting,
}

/// <summary>One part of a hero's number: where it comes from and how much it adds.</summary>
public sealed record StatSource(string Source, int Amount);

/// <summary>
/// Where each of a hero's numbers comes from (ADR-407), for the hero screen's tooltips: its own value (the roster's base, then what levels and
/// visits added), each worn artifact and complete set, skills, the specialty and temporary statuses. The lines add up to the hero's number
/// now (<see cref="Hero.TotalAttack"/>, <see cref="Hero.TotalMorale"/>, …); movement adds up to what a day gives now
/// (<see cref="MovementAllowance"/>), which differs from today's <see cref="Hero.MaxMovementPoints"/>, fixed at the turn's start, once the army or
/// the boots changed since. Lines of one source are one (two of the same ring, the hero's own
/// percent and flat movement); lines that add nothing are left out, but the first always stays.
/// </summary>
public static class HeroStatSources
{
    public static string Base => Texts.Line("hero.source.base");
    public static string LevelsAndVisits => Texts.Line("hero.source.levels");
    public static string Own => Texts.Line("hero.source.own");
    public static string NoArmy => Texts.Line("hero.source.no-army");
    public static string SlowestCreature => Texts.Line("hero.source.slowest");
    public static string PreparationDay => Texts.Line("hero.source.preparation");

    /// <summary>The lines of <paramref name="stat"/>, the first one the hero's own.</summary>
    public static IReadOnlyList<StatSource> Of(GameState state, Hero hero, HeroStat stat)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        var lines = stat switch
        {
            HeroStat.Attack or HeroStat.Defense or HeroStat.SpellPower or HeroStat.Knowledge => Primary(state, hero, stat),
            HeroStat.Morale => Morale(state, hero),
            HeroStat.Luck => Luck(state, hero),
            HeroStat.Movement => Movement(state, hero),
            _ => Scouting(state, hero),
        };
        var merged = Merge(lines).ToList();
        return [merged[0], .. merged.Skip(1).Where(l => l.Amount != 0)];
    }

    /// <summary>The number the lines add up to.</summary>
    public static int Total(IEnumerable<StatSource> lines) => lines.Sum(l => l.Amount);

    private static List<StatSource> Primary(GameState state, Hero hero, HeroStat stat)
    {
        var primary = (PrimaryStat)(int)stat;
        var own = hero.Stat(primary);
        var lines = new List<StatSource>();
        if (hero.Definition is { } id && state.HeroRoster.Contains(id) && BaseOf(state.HeroRoster.Get(id), primary) is var roster && roster <= own)
        {
            lines.Add(new(Base, roster));
            lines.Add(new(LevelsAndVisits, own - roster));
        }
        else
        {
            lines.Add(new(Own, own));
        }

        lines.AddRange(Worn(state, hero).Select(w => new StatSource(w.Name, Pick(w.Bonus, primary))));
        return lines;
    }

    private static int BaseOf(HeroDefinition definition, PrimaryStat stat) => stat switch
    {
        PrimaryStat.Attack => definition.Attack,
        PrimaryStat.Defense => definition.Defense,
        PrimaryStat.SpellPower => definition.SpellPower,
        _ => definition.Knowledge,
    };

    private static int Pick(ArtifactBonuses bonus, PrimaryStat stat) => stat switch
    {
        PrimaryStat.Attack => bonus.Attack,
        PrimaryStat.Defense => bonus.Defense,
        PrimaryStat.SpellPower => bonus.SpellPower,
        _ => bonus.Knowledge,
    };

    private static List<StatSource> Morale(GameState state, Hero hero)
    {
        List<StatSource> lines = [new(Own, hero.Morale)];
        lines.AddRange(Worn(state, hero).Select(w => new StatSource(w.Name, w.Bonus.Morale)));
        lines.Add(new(SkillName(BuiltInSkills.Leadership), SkillEffects.LeadershipMorale(hero.SkillLevelOf(BuiltInSkills.Leadership))));
        lines.AddRange(Statuses(state, hero, HeroStatusKind.Morale));
        return lines;
    }

    private static List<StatSource> Luck(GameState state, Hero hero)
    {
        List<StatSource> lines = [new(Own, hero.Luck)];
        lines.AddRange(Worn(state, hero).Select(w => new StatSource(w.Name, w.Bonus.Luck)));
        lines.AddRange(Statuses(state, hero, HeroStatusKind.Luck));
        return lines;
    }

    /// <summary>
    /// The allowance as <see cref="MovementAllowance.Daily(Hero, Creatures.CreatureCatalog)"/> builds it: the slowest creature's base, each percent
    /// source as the points it adds to that base (the rounding with the last of them), then the flat sources.
    /// </summary>
    private static List<StatSource> Movement(GameState state, Hero hero)
    {
        if (ArenaRules.IsPreparationDay(state))
        {
            return [new(PreparationDay, ArenaRules.PreparationMovement)];
        }

        var speed = MovementAllowance.SlowestMapSpeed(hero, state.Creatures);
        var basePoints = MovementAllowance.BaseForSlowestSpeed(speed);
        var logistics = SkillName(BuiltInSkills.Logistics);
        var percents = new List<StatSource>
        {
            new(Own, hero.MovementBonusPercent),
            new(logistics, SkillEffects.WithSpecialty(hero, BuiltInSkills.Logistics, SkillEffects.MovementPercent(hero.SkillLevelOf(BuiltInSkills.Logistics)))),
            new(Texts.Line("hero.source.specialty", ("skill", logistics)), SkillEffects.FlatSpecialty(hero, BuiltInSkills.Logistics)),
        };
        percents.AddRange(Worn(state, hero).Select(w => new StatSource(w.Name, w.Bonus.MovementPercent)));
        var percentTotal = percents.Sum(p => p.Amount);

        // Each percent as points of the base; what the sum loses to rounding goes to the last one that adds anything.
        var points = percents.Select(p => p with { Amount = basePoints * p.Amount / 100 }).ToList();
        var lost = (basePoints * (100 + percentTotal) / 100) - basePoints - points.Sum(p => p.Amount);
        var last = percents.FindLastIndex(p => p.Amount != 0);
        if (last >= 0)
        {
            points[last] = points[last] with { Amount = points[last].Amount + lost };
        }

        var flats = new List<StatSource> { new(Own, hero.MovementBonusFlat) };
        flats.AddRange(Worn(state, hero).Select(w => new StatSource(w.Name, w.Bonus.MovementFlat)));
        flats.AddRange(Statuses(state, hero, HeroStatusKind.Movement));

        List<StatSource> lines = [new(speed is null ? NoArmy : SlowestCreature, basePoints)];
        lines.AddRange(points.Concat(flats));
        return lines;
    }

    private static List<StatSource> Scouting(GameState state, Hero hero)
    {
        var skill = SkillEffects.WithSpecialty(hero, BuiltInSkills.Scouting, SkillEffects.ScoutingRadius(hero.SkillLevelOf(BuiltInSkills.Scouting)));
        List<StatSource> lines = [new(Base, hero.ScoutingRadius - skill - hero.Bonus.Sight), new(SkillName(BuiltInSkills.Scouting), skill)];
        lines.AddRange(Worn(state, hero).Select(w => new StatSource(w.Name, w.Bonus.Sight)));
        return lines;
    }

    /// <summary>What each worn artifact adds on its own (an assembled relic with its pieces' effects), then each set whose pieces are all worn.</summary>
    private static IEnumerable<(string Name, ArtifactBonuses Bonus)> Worn(GameState state, Hero hero)
    {
        var catalog = state.Artifacts;
        var worn = new HashSet<Common.ArtifactId>();
        foreach (var (_, id) in hero.Artifacts.AllWorn)
        {
            if (catalog.TryGet(id, out var artifact))
            {
                worn.Add(id);
                yield return (artifact.Name, ArtifactBonuses.Of(catalog.EffectsOf(artifact)));
            }
        }

        foreach (var set in catalog.Sets.Where(s => catalog.PiecesOf(s.Id).All(p => worn.Contains(p.Id))))
        {
            yield return (set.Name, ArtifactBonuses.Of(set.Bonus));
        }
    }

    /// <summary>The statuses of a kind, by the name of what gave them (a map object or a spell; else its id).</summary>
    private static IEnumerable<StatSource> Statuses(GameState state, Hero hero, HeroStatusKind kind) =>
        hero.Statuses.Where(s => s.Kind == kind).Select(s => new StatSource(SourceName(state, s.Source), s.Value));

    private static string SourceName(GameState state, string source) =>
        state.ObjectCatalog.TryGet(source, out var definition) ? definition.Name
        : state.Spells.TryGet(source, out var spell) ? spell.Name
        : source;

    private static string SkillName(SkillId skill) => BuiltInSkills.Get(skill).Name;

    /// <summary>Lines of the same source as one, in the order each source first comes.</summary>
    private static IEnumerable<StatSource> Merge(IEnumerable<StatSource> lines) =>
        lines.GroupBy(l => l.Source, StringComparer.Ordinal).Select(g => new StatSource(g.Key, g.Sum(l => l.Amount)));
}
