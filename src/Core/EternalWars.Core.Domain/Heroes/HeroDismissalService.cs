using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>Dismisses a hero (HXS-10, ADR-407) by the rules of <see cref="HeroDismissal"/>.</summary>
internal sealed class HeroDismissalService(GameState state, IEventPublisher events)
{
    /// <summary>
    /// The player's hero, on the map or in a garrison, leaves the game with everything it has; a garrison hero leaves the garrison's troops in
    /// the town. It is not kept in the taverns as a retreating hero is (ADR-081): the pools offer a roster hero again once it is off the map
    /// (<see cref="TavernRules.Taken"/>), as a new hire. It stops governing (ADR-063). Its id is never given to another hero, as no
    /// removed hero's is (<see cref="GameState.NextUnusedHeroId"/>).
    /// </summary>
    internal void Dismiss(PlayerId player, HeroId heroId)
    {
        var hero = state.FindHero(heroId) ?? throw new CommandRefusedException($"Unknown hero {heroId}.");
        if (HeroDismissal.Check(state, player, hero) is { } refusal)
        {
            throw new CommandRefusedException(refusal);
        }

        var governed = state.ObjectsOf<Town>().Where(t => t.Governor == hero.Id).ToList();
        var garrison = state.GarrisonOf(hero.Id);
        if (garrison is not null)
        {
            garrison.GarrisonHero = null;
        }
        else
        {
            state.RemoveHero(hero);
        }

        foreach (var town in governed)
        {
            town.Governor = null;
        }

        foreach (var town in governed)
        {
            events.Publish(new GovernorChanged(town.Id, hero.Id, null));
        }

        events.Publish(new HeroDismissed(hero.Id, hero.Owner, garrison?.Id));
    }
}
