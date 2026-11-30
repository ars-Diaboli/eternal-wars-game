using System.Globalization;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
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
    public static string? Check(GameState state, PlayerId player, Hero hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        if (hero.Owner != player || state.FindHero(hero.Id) != hero)
        {
            return $"{hero.Name} is not one of {state.GetPlayer(player).Name}'s heroes.";
        }

        // A question or a battle of the hero in any open turn's slot too (a simultaneous day, ADR-366).
        if (state.PendingDecision is not null
            || state.TurnSlots.Busy.Any(s => s.Slot.Decision?.Hero == hero.Id || s.Slot.Battle is { } battle && (battle.Attacker.Hero == hero.Id || battle.Defender.Hero == hero.Id)))
        {
            return CommandGuard.DecisionPending;
        }

        if (state.Rules.Tournament)
        {
            return "A tournament's hero is replaced only once it has fallen.";
        }

        if (state.Rules.Elimination && !state.HeroesOf(player).Any(h => h != hero) && !state.ObjectsOf<Town>().Any(t => t.Owner == player))
        {
            return $"{hero.Name} is the last hero of a player without a town: dismissing it would lose the game.";
        }

        var conditions = state.Rules.Victory.Concat(state.Rules.Defeat).ToList();
        if (conditions.Any(c => c.Hero == hero.Id) || state.MapEvents.WatchedHeroes.Contains(hero.Id))
        {
            return $"The map's conditions name {hero.Name}.";
        }

        if (conditions.FirstOrDefault(c => c.Artifact is { } named && hero.Artifacts.Has(named)) is { Artifact: { } artifact })
        {
            return $"{hero.Name} carries {state.Artifacts.Get(artifact).Name}, which the map's conditions name.";
        }

        if (state.Options.CarriedHeroes?.Any(c => c.Hero == hero.Definition) == true)
        {
            return $"The campaign carries {hero.Name} on.";
        }

        return GrailRules.Carries(state, hero) ? $"{hero.Name} carries the Grail." : null;
    }

    /// <summary>
    /// The question asked before: "Dismiss Orrin? The army, the war machines and 9 artifacts are lost; Orrin returns to the tavern at level 1."
    /// It names only what the hero has (a garrison hero's army stays in its town), and says a hero no tavern offers is gone for good.
    /// </summary>
    public static string Question(GameState state, Hero hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        var lost = new List<(string Text, bool Plural)>();
        if (state.GarrisonOf(hero.Id) is null && !hero.Army.IsEmpty)
        {
            lost.Add(("the army", false));
        }

        if (hero.WarMachines.Count > 0)
        {
            lost.Add(hero.WarMachines.Count == 1 ? ("the war machine", false) : ("the war machines", true));
        }

        if (hero.HasSpellBook)
        {
            lost.Add(("the spell book", false));
        }

        var artifacts = hero.Artifacts.AllWorn.Count() + hero.Artifacts.Backpack.Count;
        if (artifacts > 0)
        {
            lost.Add(artifacts == 1 ? ("1 artifact", false) : (artifacts.ToString(CultureInfo.InvariantCulture) + " artifacts", true));
        }

        var returns = hero.Definition is { } roster && TavernRules.OffersAgain(state, roster)
            ? $"{hero.Name} returns to the tavern at level 1."
            : $"{hero.Name} is gone for good.";
        if (lost.Count == 0)
        {
            return $"Dismiss {hero.Name}? {returns}";
        }

        var listed = lost.Count == 1 ? lost[0].Text : string.Join(", ", lost.SkipLast(1).Select(l => l.Text)) + " and " + lost[^1].Text;
        var verb = lost.Count > 1 || lost[0].Plural ? "are" : "is";
        return $"Dismiss {hero.Name}? {char.ToUpperInvariant(listed[0])}{listed[1..]} {verb} lost; {returns}";
    }
}
