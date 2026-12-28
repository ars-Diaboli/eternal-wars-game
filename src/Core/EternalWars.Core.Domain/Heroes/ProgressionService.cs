using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Events;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>
/// Hero levels (ADR-048): every <see cref="ExperienceTable"/> level gives one skill point, spent on one of the skills
/// <see cref="SkillOffers"/> proposes, and one primary stat point (<see cref="StatGrowth"/>, ADR-055). Human players choose through a <see cref="LevelUpDecision"/>, during their own turn
/// (a defender who levels up in the attacker's turn chooses when its turn starts); computer players take <see cref="SkillOffers.ComputerChoice"/>.
/// </summary>
public sealed class ProgressionService(GameState state, IEventPublisher events) : Turns.ITurnPhaseParticipant
{
    private readonly DecisionSteps _steps = new(state, events);

    void Turns.ITurnPhaseParticipant.StartWeek() => ExpireStatuses(state.Heroes.Concat(state.GarrisonHeroes), StatusExpiry.EndOfWeek);

    void Turns.ITurnPhaseParticipant.PrepareTurn(Common.PlayerId player) => ExpireStatuses(state.AllHeroesOf(player), StatusExpiry.EndOfDay);

    void Turns.ITurnPhaseParticipant.OpenTurn(Common.PlayerId player) => OfferNext();

    /// <summary>Adds experience and offers any level-ups that are due now.</summary>
    internal void GrantExperience(Hero hero, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        amount = Math.Min(amount, int.MaxValue - hero.Experience);
        hero.Experience += amount;
        events.Publish(new HeroExperienceGained(hero.Id, amount, hero.Experience));
        OfferNext();
    }

    /// <summary>Takes every level-up due now with the game's choices (the first skill offered), for a hero freed from a prison (ADR-068).</summary>
    internal void LevelUpAutomatically(Hero hero)
    {
        while (hero.PendingLevelUps > 0)
        {
            LevelUp(hero, Offers(hero) is [var first, ..] ? first : (SkillId?)null, RollStat(hero));
        }
    }

    /// <summary>A war lodge or field site teaches every call through its level. The Warcry skill limits battle use.</summary>
    internal void TeachWarcries(Hero hero, MapObjectId source, int level)
    {
        if (level > hero.WarcriesLearned)
        {
            hero.WarcriesLearned = level;
            events.Publish(new WarcriesLearned(hero.Id, source, level));
        }
    }

    /// <summary>A map object raises a primary stat (ADR-068).</summary>
    internal void RaiseStat(Hero hero, PrimaryStat stat, int amount)
    {
        for (var i = 0; i < amount; i++)
        {
            hero.Raise(stat);
        }

        events.Publish(new HeroPrimaryStatRaised(hero.Id, stat, amount, hero.Stat(stat)));
    }

    /// <summary>
    /// Mana given above the daily regain (a map event, a Pandora's Box): up to <see cref="ManaRules.MostMana"/>; <see cref="HeroManaRestored"/>
    /// when it rose, nothing otherwise.
    /// </summary>
    internal void GainMana(Hero hero, int amount)
    {
        if (amount > 0 && Math.Min(ManaRules.MostMana(hero.MaxMana), hero.Mana + amount) is var raised && raised > hero.Mana)
        {
            hero.Mana = raised;
            events.Publish(new HeroManaRestored(hero.Id, hero.Mana, hero.MaxMana));
        }
    }

    /// <summary>Morale and luck until the hero's next battle from <paramref name="source"/> (a map event, a Pandora's Box): each that is not 0.</summary>
    internal void GrantForNextBattle(Hero hero, string source, int morale, int luck)
    {
        if (morale != 0)
        {
            GrantStatus(hero, new HeroStatus(source, HeroStatusKind.Morale, morale, StatusExpiry.NextBattle));
        }

        if (luck != 0)
        {
            GrantStatus(hero, new HeroStatus(source, HeroStatusKind.Luck, luck, StatusExpiry.NextBattle));
        }
    }

    /// <summary>Gives a hero a temporary status (ADR-068); one of the same source and kind is replaced.</summary>
    internal void GrantStatus(Hero hero, HeroStatus status)
    {
        hero.AddStatus(status);
        events.Publish(new HeroStatusGained(hero.Id, status));
    }

    /// <summary>Ends the statuses of the given heroes that last until <paramref name="expiry"/>; quiet for heroes without any.</summary>
    internal void ExpireStatuses(IEnumerable<Hero> heroes, StatusExpiry expiry)
    {
        foreach (var hero in heroes.OrderBy(h => h.Id.Value).ToList())
        {
            if (hero.RemoveStatuses(expiry) is { Count: > 0 } ended)
            {
                events.Publish(new HeroStatusesExpired(hero.Id, ended));
            }
        }
    }

    /// <summary>
    /// Resolves computer heroes' level-ups at once and, if nothing else is pending, asks the current human player
    /// about the first of its heroes with a level-up due (on a simultaneous day, in that player's own turn, ADR-366).
    /// </summary>
    internal void OfferNext()
    {
        if (state.PendingDecision is not null)
        {
            return;
        }

        foreach (var hero in state.Heroes.Concat(state.GarrisonHeroes).Where(h => h.PendingLevelUps > 0 && !state.GetPlayer(h.Owner).IsHuman).ToList())
        {
            while (hero.PendingLevelUps > 0)
            {
                var offers = Offers(hero);
                LevelUp(hero, SkillOffers.ComputerChoice(offers), RollStat(hero));
            }
        }

        if (!state.IsStarted)
        {
            return;
        }

        // The current player's heroes; on a simultaneous day the current player is the turn the game is in, with its own questions (ADR-366).
        var person = state.CurrentPlayer;
        foreach (var hero in (person.IsHuman ? state.AllHeroesOf(person.Id) : []).Where(h => h.PendingLevelUps > 0).ToList())
        {
            var options = Offers(hero);
            var stat = RollStat(hero);
            if (options.Count == 0)
            {
                // Everything is learned: the level and its stat point count, there is nothing to choose.
                LevelUp(hero, null, stat);
                continue;
            }

            _steps.Ask(new LevelUpDecision(hero.Id, hero.Level + 1, options, stat));
            return;
        }
    }

    internal void Choose(SkillId skill)
    {
        var decision = _steps.TakeDecision<LevelUpDecision>(KeyedLine.Of("refusal.no-level-up"));

        // A replay recorded before the rework names the old id (ADR-072).
        skill = BuiltInSkills.Resolve(skill);
        if (!decision.Options.Contains(skill))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.skill.not-an-offer", ("skill", skill)));
        }

        var hero = state.GetHero(decision.Hero);
        _steps.Resolve(decision);
        LevelUp(hero, skill, decision.Stat);
        OfferNext();
    }

    /// <summary>The town whose school counts as the hero's own: its roster town, else its preferred creature's town.</summary>
    public static TownTypeId? TownOf(GameState state, Hero hero) =>
        hero.Definition is { } id && state.HeroRoster.Contains(id) ? state.HeroRoster.Get(id).Town
        : hero.PreferredCreature is { } line && state.Creatures.TryGet(line, out var creature) ? creature.Town
        : null;

    private IReadOnlyList<SkillId> Offers(Hero hero) => SkillOffers.Generate(hero, TownOf(state, hero), state.Random, state.Rules.Bans);

    /// <summary>The stat the next level raises, rolled after the skill offers so the prompt can show it (ADR-055).</summary>
    private PrimaryStat RollStat(Hero hero) => StatGrowth.Roll(hero.Class, hero.Level + 1, state.Random, TownOf(state, hero));

    private void LevelUp(Hero hero, SkillId? skill, PrimaryStat stat)
    {
        hero.Level++;
        if (skill is { } raised)
        {
            hero.Skills.Raise(raised);
        }

        hero.Raise(stat);
        events.Publish(new HeroLeveledUp(hero.Id, hero.Level, skill, skill is { } learned ? hero.Skills.Level(learned) : SkillLevel.None, stat, hero.Stat(stat)));
    }
}
