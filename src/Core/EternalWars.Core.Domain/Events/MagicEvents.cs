using EternalWars.Core.Domain.Common;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Events;

/// <summary>A hero learned spells from a town's mage guild (ADR-110) or a shrine. Town is the teaching object's id.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record SpellsLearned(HeroId Hero, MapObjectId Town, IReadOnlyList<Common.SpellId> Spells) : IEvent;

/// <summary>
/// A hero's known spells rose to the rank its school's Mastery allows, free, in a town whose guild or spell building offers them (ADR-072, ADR-122):
/// spell id → new rank, in guild order.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record SpellsRaised(HeroId Hero, MapObjectId Town, IReadOnlyList<SpellRank> Spells) : IEvent;

/// <summary>A spell at a rank (1–3).</summary>
public sealed record SpellRank(Common.SpellId Spell, int Rank);

/// <summary>
/// Published after a war lodge or field lesson raises a hero's known warcries through <paramref name="Level"/> (ADR-071).
/// Town identifies the teaching object.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record WarcriesLearned(HeroId Hero, MapObjectId Town, int Level) : IEvent;

/// <summary>A hero bought a spell book in a town's mage guild (ADR-071).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record SpellBookBought(MapObjectId Town, HeroId Hero) : IEvent;

/// <summary>A hero's mana went down by <paramref name="Spent"/>, to <paramref name="Mana"/> (spells cast in a battle, ADR-110).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroManaSpent(HeroId Hero, int Spent, int Mana, int MaxMana) : IEvent;
