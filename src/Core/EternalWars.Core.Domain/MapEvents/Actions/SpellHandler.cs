using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Teaches the hero a spell; it needs a spell book.</summary>
internal sealed class SpellHandler : HeroActionHandler<SpellAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, SpellAction action)
    {
        if (hero.HasSpellBook && context.State.Spells.Contains(action.Spell) && hero.Learn(action.Spell))
        {
            context.Events.Publish(new MapEventSpellLearned(hero.Id, action.Spell));
        }
    }

    protected override KeyedLine Describe(GameState state, SpellAction action) => KeyedLine.Of("event.gain.spell", ("spell", NameOf(action, state)));

    protected override string Line(SpellAction action, GameState? state) => Texts.Line("event.do.spell", ("spell", NameOf(action, state)));

    private static string NameOf(SpellAction action, GameState? state) =>
        state is not null && state.Spells.TryGet(action.Spell, out var spell) ? spell.Name : action.Spell.Value;

    protected override EventWorth Worth(IMapEventValuer valuer, SpellAction action) =>
        valuer.Hero is { HasSpellBook: true } hero && !hero.Spells.ContainsKey(action.Spell) && valuer.State.Spells.TryGet(action.Spell, out var taught)
            ? EventWorth.Gain(400 * taught.Level)
            : EventWorth.Nothing;
}
