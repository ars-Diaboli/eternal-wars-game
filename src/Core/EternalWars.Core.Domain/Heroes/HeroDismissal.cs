using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>
/// Dismissing a hero (HXS-10, ADR-407): it leaves the game with its army, war machines, spell book and every artifact, and nothing drops on
/// the map. A garrison hero leaves its town's garrison behind. A hero the taverns offer (<see cref="TavernRules.OffersAgain"/>) goes back into
/// their pools as the roster defines it, so a tavern may offer it again as a new hire; any other is gone. The checks are the hero screen's greyed reasons.
/// </summary>
public static class HeroDismissal
{
    /// <summary>Why <paramref name="player"/> cannot dismiss <paramref name="hero"/> (on the map or in a garrison) now, or null.</summary>
    public static KeyedLine? Check(GameState state, PlayerId player, Hero hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        if (hero.Owner != player || state.FindHero(hero.Id) != hero)
        {
            return KeyedLine.Of("refusal.dismiss.not-of-player", ("hero", hero.Name), ("player", state.GetPlayer(player).Name));
        }

        // A question or a battle of the hero in any open turn's slot too (a simultaneous day, ADR-366).
        if (state.PendingDecision is not null
            || state.TurnSlots.Busy.Any(s => s.Slot.Decision?.Hero == hero.Id || s.Slot.Battle is { } battle && (battle.Attacker.Hero == hero.Id || battle.Defender.Hero == hero.Id)))
        {
            return CommandGuard.DecisionPending;
        }

        if (state.Rules.Tournament)
        {
            return KeyedLine.Of("refusal.dismiss.tournament");
        }

        if (state.Rules.Elimination && !state.HeroesOf(player).Any(h => h != hero) && !state.ObjectsOf<Town>().Any(t => t.Owner == player))
        {
            return KeyedLine.Of("refusal.dismiss.last-hero", ("hero", hero.Name));
        }

        var conditions = state.Rules.Victory.Concat(state.Rules.Defeat).ToList();
        if (conditions.Any(c => c.Hero == hero.Id) || state.MapEvents.WatchedHeroes.Contains(hero.Id))
        {
            return KeyedLine.Of("refusal.dismiss.condition-hero", ("hero", hero.Name));
        }

        if (conditions.FirstOrDefault(c => c.Artifact is { } named && hero.Artifacts.Has(named)) is { Artifact: { } artifact })
        {
            return KeyedLine.Of("refusal.dismiss.condition-artifact", ("hero", hero.Name), ("artifact", state.Artifacts.Get(artifact).Name));
        }

        if (state.Options.CarriedHeroes?.Any(c => c.Hero == hero.Definition) == true)
        {
            return KeyedLine.Of("refusal.dismiss.campaign", ("hero", hero.Name));
        }

        return GrailRules.Carries(state, hero) ? KeyedLine.Of("refusal.dismiss.grail", ("hero", hero.Name)) : null;
    }

    /// <summary>The confirmation names only possessions that leave with this hero. Town troops stay in their garrison.</summary>
    public static DismissalSummary Question(GameState state, Hero hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        var losses = new List<string>();
        var garrison = state.GarrisonOf(hero.Id);
        if (garrison is null && !hero.Army.IsEmpty)
        {
            var troops = hero.Army.Stacks.GroupBy(s => s.Stack.Creature)
                .Select(group => $"{group.Sum(s => (long)s.Stack.Count)} {Texts.Shown(state.Creatures.Get(group.Key).Name)}");
            losses.Add(Texts.Line("hero.loss-army", ("troops", string.Join(", ", troops))));
        }

        if (hero.WarMachines.Count > 0)
        {
            var machines = hero.WarMachines.Order().Select(slot => Texts.Shown(TownRules.WarMachineName(state, hero, slot)));
            losses.Add(Texts.Line("hero.loss-machines", ("machines", string.Join(", ", machines))));
        }

        if (hero.HasSpellBook)
        {
            losses.Add(Texts.Line("hero.loss-book"));
        }

        AddArtifacts(Texts.Key("hero.loss-worn"), hero.Artifacts.AllWorn.Select(w => w.Id));
        AddArtifacts(Texts.Key("hero.loss-pack"), hero.Artifacts.Backpack);
        foreach (var town in state.ObjectsOf<Town>().Where(t => t.Governor == hero.Id))
        {
            losses.Add(Texts.Line("hero.loss-governor", ("town", town.Name)));
        }

        var outcome = hero.Definition is { } roster && TavernRules.OffersAgain(state, roster)
            ? Texts.Line("hero.dismiss-returns", ("hero", hero.Name))
            : Texts.Line("hero.dismiss-gone", ("hero", hero.Name));
        if (garrison is not null)
        {
            outcome += " " + Texts.Line("hero.dismiss-garrison", ("town", garrison.Name));
        }

        return new DismissalSummary(Texts.Line("hero.dismiss-title", ("hero", hero.Name)), losses, outcome);

        void AddArtifacts(string key, IEnumerable<ArtifactId> items)
        {
            var names = items.Select(id => Texts.Shown(state.Artifacts.Get(id).Name)).ToList();
            if (names.Count > 0)
            {
                losses.Add(Texts.Line(key, ("count", names.Count), ("items", string.Join(", ", names))));
            }
        }
    }
}

public sealed record DismissalSummary(string Title, IReadOnlyList<string> Losses, string Outcome);
