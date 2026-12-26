using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Magic.AdventureSpells;

/// <summary>
/// Dimension Door: once a day (twice at rank III), up to 6 tiles (9 from rank II) in a straight line on the same level to an explored, free,
/// passable and unguarded tile.
/// </summary>
internal sealed class DimensionDoorHandler : AdventureSpellHandler
{
    public override Common.SpellId Spell => AdventureMagic.DimensionDoor;

    public override bool NeedsTarget(GameState state, Hero hero) => true;

    public override KeyedLine? Refusal(GameState state, Hero hero, int rank, MapPosition? target, bool aimed)
    {
        if (hero.Statuses.FirstOrDefault(s => s.Source == Spell && s.Kind == HeroStatusKind.Cast) is { } used
            && used.Value >= AdventureMagic.DimensionDoorCasts(rank))
        {
            return KeyedLine.Plural("refusal.dimension-door.daily", AdventureMagic.DimensionDoorCasts(rank));
        }

        return aimed ? DoorRefusal(state, hero, target, AdventureMagic.DimensionDoorRange(rank)) : null;
    }

    public override string Aim(int rank) =>
        Texts.Line("aim.dimension-door", ("tiles", AdventureMagic.DimensionDoorRange(rank)));

    public override void Cast(AdventureCast cast)
    {
        var used = cast.Hero.Statuses.FirstOrDefault(s => s.Source == cast.Spell && s.Kind == HeroStatusKind.Cast)?.Value ?? 0;
        cast.Relocate(cast.Target!.Value);
        cast.Mark(new HeroStatus(cast.Spell.Value, HeroStatusKind.Cast, used + 1, StatusExpiry.EndOfDay));
    }

    private static KeyedLine? DoorRefusal(GameState state, Hero hero, MapPosition? target, int range)
    {
        if (target is not { } to)
        {
            return KeyedLine.Of("refusal.dimension-door.needs-tile");
        }

        var (dx, dy) = (to.X - hero.Position.X, to.Y - hero.Position.Y);
        var distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (to.Level != hero.Position.Level || distance == 0 || distance > range || (dx != 0 && dy != 0 && Math.Abs(dx) != Math.Abs(dy)))
        {
            return KeyedLine.Of("refusal.dimension-door.range", ("range", range));
        }

        if (!state.Map.Contains(to) || !state.Fog.IsExplored(hero.Owner, to))
        {
            return KeyedLine.Of("refusal.dimension-door.explored");
        }

        if (state.Map.RockBetween(hero.Position, to)) return KeyedLine.Of("refusal.dimension-door.rock");

        return MovementRules.CheckTile(state, to) != MoveResult.Moved || state.HeroAt(to) is not null || state.ObjectCellAt(to) is not null || state.IsGuarded(to)
            ? KeyedLine.Of("refusal.dimension-door.free-tile")
            : null;
    }
}
