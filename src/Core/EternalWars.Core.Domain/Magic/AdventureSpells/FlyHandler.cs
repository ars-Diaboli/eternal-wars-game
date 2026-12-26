using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Magic.AdventureSpells;

/// <summary>Flight is a movement ability, never a request to relocate the caster (ADR-767).</summary>
internal sealed class FlyHandler : AdventureSpellHandler
{
    public override SpellId Spell => AdventureMagic.Fly;

    public override KeyedLine? Refusal(GameState state, Hero hero, int rank, MapPosition? target, bool aimed) =>
        hero.IsFlying ? KeyedLine.Of("refusal.fly.active") : target.HasValue ? KeyedLine.Of("refusal.fly.target") : null;

    public override void Cast(AdventureCast cast) =>
        cast.Mark(new HeroStatus(cast.Spell.Value, HeroStatusKind.Flight, cast.Rank, StatusExpiry.EndOfDay));
}
