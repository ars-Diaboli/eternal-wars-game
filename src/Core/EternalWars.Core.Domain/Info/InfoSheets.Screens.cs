using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Info;

public static partial class InfoSheets
{
    // Kingdom overview --------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A row of the kingdom overview (ADR-077): what it pays (or, for a provider, what a week brings and what waits there), then the town's, the
    /// mine's, the provider's or the hero's own sheet.
    /// </summary>
    public static InfoSheet Income(GameState state, PlayerId viewer, IncomeRow row, bool detailed)
    {
        InfoLine pays = row is { Kind: IncomeSourceKind.Provider, Object: { } at } && state.FindObject(at) is { } provider
            ? Texts.Line("info.week-brings", ("income", ResourceProviderRules.DescribeWeek(provider.Definition, state.Date)), ("stored", Cost(row.Stored)))
            : row.Detail.Length > 0 ? Texts.Line("info.pays-from", ("income", Cost(row.Daily)), ("source", row.Detail))
            : Texts.Line("info.pays", ("income", Cost(row.Daily)));
        var source = row switch
        {
            { Hero: { } hero } => Hero(state, state.GetHero(hero), viewer, detailed),
            { Object: { } id } when state.FindObject(id) is { } mapObject => MapObject(state, viewer, mapObject, detailed),
            _ => new InfoSheet(row.Name, row.Kind.Name(), []),
        };
        return source with { Lines = [pays, .. source.Lines] };
    }

    /// <summary>The overview's totals: what the towns, the mines and the heroes pay a day, and what waits at the providers.</summary>
    public static InfoSheet KingdomTotal(KingdomOverview overview)
    {
        var lines = new List<InfoLine>();
        foreach (var (kind, line) in new[]
                 {
                     (IncomeSourceKind.Town, Texts.Key("info.towns-pay")), (IncomeSourceKind.Mine, Texts.Key("info.mines-pay")), (IncomeSourceKind.Hero, Texts.Key("info.heroes-pay")),
                 })
        {
            var rows = overview.Rows.Where(r => r.Kind == kind).ToList();
            if (rows.Count > 0)
            {
                lines.Add(Texts.Line(line, ("count", rows.Count), ("income", Cost(rows.Aggregate(ResourceSet.Empty, (total, r) => total + r.Daily)))));
            }
        }

        lines.Add(Texts.Line("info.every-day-total", ("income", Cost(overview.DailyTotal))));
        if (overview.StoredTotal != ResourceSet.Empty)
        {
            lines.Add(Texts.Line("info.waiting-at-providers", ("stored", Cost(overview.StoredTotal))));
        }

        return new InfoSheet(Texts.Line("info.every-day"), Texts.Line("info.kingdom-income"), lines);
    }

    // Tavern ------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A hero the town's tavern offers (ADR-060, ADR-081): a roster hero's class, specialty, stats, starting skills and what each does, its preferred
    /// creature and the troops it brings, the price and why it is refused; a hero of the player's own coming back, as its hero sheet.
    /// </summary>
    public static InfoSheet TavernHero(GameState state, PlayerId viewer, Town town, HeroDefinition offer, bool detailed)
    {
        InfoLine hire = TavernRules.CheckHire(state, town, offer.Id) is { } refusal
            ? Texts.Line("info.cannot-be-hired", ("reason", refusal)) : Texts.Line("info.hire-for", ("cost", Cost(TavernRules.HeroCost)));
        if (TavernRules.Returning(state, viewer, offer.Id) is { } back)
        {
            var sheet = Hero(state, back, viewer, detailed);
            return sheet with { Kind = Texts.Line("info.waiting-in-taverns", ("hero", sheet.Kind)), Lines = [Texts.Line("info.comes-back"), .. sheet.Lines, hire] };
        }

        var lines = new List<InfoLine>
        {
            HeroStats(offer.Attack, offer.Defense, offer.SpellPower, offer.Knowledge),
            Texts.Line("info.specialty", ("specialty", offer.Specialty.Describe(state.Spells))),
        };
        foreach (var (skill, level) in offer.StartingSkills)
        {
            lines.Add(BuiltInSkills.Contains(skill) ? Texts.Labelled(SkillAt(BuiltInSkills.Get(skill).Name, level), BuiltInSkills.Get(skill).Description) : SkillAt(skill.Value, level));
        }

        if (offer.Class == HeroClass.Mage && !BuiltInSkills.IsPrimalFuryTown(offer.Town) && offer.FirstSpell is { } first)
        {
            lines.Add(Texts.Line("info.starts-with-spell", ("spell", state.Spells.TryGet(first, out var spell) ? spell.Name : first.Value))); // ADR-511
        }

        var preferred = state.Creatures.TryGet(offer.PreferredCreature, out var creature) ? creature.Name : offer.PreferredCreature.Value;
        lines.Add(Texts.Line("info.prefers", ("creature", preferred), ("attack", SkillEffects.PreferredAttack), ("defense", SkillEffects.PreferredDefense),
            ("speed", SkillEffects.PreferredSpeed)));
        lines.Add(TavernRules.StarterArmyText(state, offer) is { } army ? Texts.Line("info.brings", ("army", army)) : Texts.Line("info.no-army"));
        lines.Add(hire);
        if (detailed)
        {
            lines.Add(InfoLine.Of(Id(offer.Id),
                Texts.Line("info.pool-rank", ("rank", TavernRules.RankOf(offer.Town, offer) + 1), ("ranks", TavernRules.RankCount(offer.Town)))));
        }

        return new InfoSheet(offer.Name, Texts.Line(offer.Town == town.TownType ? Texts.Key("info.native-for-hire") : Texts.Key("info.for-hire"),
            ("class", offer.Class.DisplayName()), ("town", offer.Town)), lines);
    }

    // Decision prompts --------------------------------------------------------------------------------------------------------

    /// <summary>
    /// What a decision prompt is about (ADR-154): the object the hero visits, the stack that offers to join or flees, the hero who levels up or whose
    /// army is full. Null for a prompt with nothing more to show (a map event's message, the battle, the exchange).
    /// </summary>
    public static InfoSheet? Decision(GameState state, PlayerId viewer, PendingDecision decision, bool detailed)
    {
        switch (decision)
        {
            case GuardEncounterDecision guard when state.Creatures.Contains(guard.Creature):
                var sheet = Creature(state, guard.Creature, detailed, new ShownStack(guard.Creature, guard.Count, guard.Count, guard.Count));
                return sheet with { Kind = guard.Offer == GuardOffer.Join ? Texts.Line("info.neutral-stack-joins") : Texts.Line("info.neutral-stack-flees") };
            case LevelUpDecision or MapEventArmyDecision:
                return Hero(state, state.GetHero(decision.Hero), viewer, detailed);
        }

        var hero = state.GetHero(decision.Hero).Name;
        (MapObjectId Object, string Offer)? visit = decision switch
        {
            TreasureChestDecision d => (d.Chest, Texts.Line("info.chest", ("gold", d.Gold), ("experience", d.Experience), ("hero", hero))),
            TrainingDecision d => (d.Site, Texts.Line(d.CanDecline ? Texts.Key("info.training") : Texts.Key("info.training-paid"), ("hero", hero))),
            DepositDecision d => (d.Deposit, Texts.Line("info.deposit", ("price", Cost(d.Price)))),
            CartographerDecision d => (d.Cartographer,
                Texts.Line(d.Level == 0 ? Texts.Key("info.cartographer-surface") : Texts.Key("info.cartographer-underground"), ("price", d.Price))),
            SphinxDecision d => (d.Sphinx, Texts.Line("info.sphinx", ("question", d.Question))),
            PandorasBoxDecision d => (d.Box, Texts.Line("info.pandoras-box")),
            WitchHutDecision d => (d.Hut, Texts.Line("info.witch-hut", ("hero", hero), ("skills", string.Join(", ", d.Options.Select(s => Texts.Shown(BuiltInSkills.Get(s).Name)))))),
            TownGateDecision d => (d.Gate, Texts.Line("info.town-gate",
                ("towns", string.Join(", ", d.Towns.Select(t => t.Available ? Texts.Shown(t.Name) : Texts.Line("info.town-gate-blocked", ("town", t.Name))))))),
            _ => null,
        };
        if (visit is not { } v || state.FindObject(v.Object) is not { } mapObject)
        {
            return null;
        }

        // The hero is visiting it: what it offers now stands for "visit it to see"; an arena box shows what it holds instead (ARN-2 c).
        var shown = MapObject(state, viewer, mapObject, detailed, visiting: true);
        return decision is PandorasBoxDecision && AdventureIntel.ArenaContents(state, mapObject).Count > 0 ? shown
            : shown with { Lines = [v.Offer, .. shown.Lines] };
    }

    /// <summary>A skill a hero is offered (a level-up or a witch hut): the level it would learn, what it does, the hero's specialty in it.</summary>
    public static InfoSheet SkillChoice(Hero hero, SkillId skill, bool detailed)
    {
        var current = hero.Skills.Level(skill);
        var next = current + 1;
        var sheet = Skill(skill, next, detailed, hero);
        var max = BuiltInSkills.Get(skill).MaxLevel;
        var first = Texts.Line(current > SkillLevel.None ? Texts.Key("info.would-learn-from") : Texts.Key("info.would-learn"),
            ("hero", hero.Name), ("level", next.Name()), ("max", max.Name()), ("now", current.Name()));
        return sheet with { Lines = [first, .. sheet.Lines.Skip(1)] };
    }
}
