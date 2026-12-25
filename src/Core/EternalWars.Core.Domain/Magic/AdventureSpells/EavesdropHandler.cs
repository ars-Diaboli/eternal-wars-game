using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Magic.AdventureSpells;

/// <summary>
/// Eavesdrop: what a town of another player, not an ally, or a neutral one shows, in sight (rank I) or explored (from rank II); at rank III the
/// hero keeps listening to it for the week.
/// </summary>
internal sealed class EavesdropHandler : AdventureSpellHandler
{
    public override Common.SpellId Spell => AdventureMagic.Eavesdrop;

    public override bool NeedsTarget(GameState state, Hero hero) => true;

    public override KeyedLine? Refusal(GameState state, Hero hero, int rank, MapPosition? target, bool aimed)
    {
        if (!aimed)
        {
            return null;
        }

        if (AdventureMagic.EavesdropTown(state, target) is not { } town)
        {
            return KeyedLine.Of("refusal.eavesdrop.needs-town");
        }

        if (town.Owner is { } owner && (owner == hero.Owner || state.AreAllies(owner, hero.Owner)))
        {
            return KeyedLine.Of("refusal.eavesdrop.enemy-only");
        }

        return rank >= 2
            ? AdventureIntel.Explored(state, hero.Owner, town) ? null : KeyedLine.Of("refusal.eavesdrop.explored")
            : AdventureIntel.InSight(state, hero.Owner, town) ? null : KeyedLine.Of("refusal.eavesdrop.in-sight");
    }

    public override string Aim(int rank) => Texts.Line(rank >= 2 ? Texts.Key("aim.eavesdrop") : Texts.Key("aim.eavesdrop-sight"));

    public override void Cast(AdventureCast cast)
    {
        var hero = cast.Hero;
        var listened = AdventureMagic.EavesdropTown(cast.State, cast.Target)!;
        if (cast.Rank >= 3)
        {
            cast.Mark(new HeroStatus(cast.Spell.Value, HeroStatusKind.Cast, listened.Id.Value, StatusExpiry.EndOfWeek));
        }

        cast.Events.Publish(new TownOverheard(hero.Id, hero.Owner, AdventureIntel.Town(cast.State, listened, hero.Owner)));
    }
}
