using EternalWars.Core.Domain.Common;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Events;

/// <summary>
/// One step on the adventure map. A multi-step move publishes one per step, so views can animate them in order. <paramref name="Passing"/>: the
/// hero means to walk on past <paramref name="To"/>, maybe with a later command (ADR-761).
/// </summary>
[SeenBy(Audience.Special)]
public sealed record HeroMoved(HeroId Hero, MapPosition From, MapPosition To, int RemainingMovementPoints, bool Passing = false, IReadOnlyList<MapPosition>? FlightPath = null) : IEvent;

[SeenBy(Audience.Special)]
public sealed record HeroTeleported(HeroId Hero, MapPosition From, MapPosition To) : IEvent;

[SeenBy(Audience.Witnesses)]
public sealed record HeroMovementRestored(HeroId Hero, int MovementPoints) : IEvent;

/// <summary>A hero regained mana at the start of its owner's turn (ADR-063).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroManaRestored(HeroId Hero, int Mana, int MaxMana) : IEvent;

[SeenBy(Audience.Witnesses)]
public sealed record HeroExperienceGained(HeroId Hero, int Amount, int Total) : IEvent;

/// <summary>
/// The hero's movement points for today changed by <paramref name="Amount"/> (negative: lost) without a step: a map object added some (Fountain of
/// Youth, Mineral Spring, Stables; ADR-068), a map event changed them, a wrong sphinx answer ended the day's movement, a pickup grabbed from the next
/// tile cost the step (both ADR-528). <paramref name="MovementPoints"/> is what is left.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroMovementGained(HeroId Hero, int Amount, int MovementPoints) : IEvent;

/// <summary>A map object raised a primary stat by <paramref name="Amount"/> to <paramref name="Value"/> (Arena, Colosseum, Library; ADR-068).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroPrimaryStatRaised(HeroId Hero, Heroes.PrimaryStat Stat, int Amount, int Value) : IEvent;

/// <summary>A hero gained a temporary status from a map object (ADR-068); it replaced any status of the same source and kind.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroStatusGained(HeroId Hero, Heroes.HeroStatus Status) : IEvent;

/// <summary>Temporary statuses of a hero ended: after its battle, at its owner's turn start, or when a week started (ADR-068).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroStatusesExpired(HeroId Hero, IReadOnlyList<Heroes.HeroStatus> Statuses) : IEvent;

/// <summary>A war machine of the hero was destroyed in battle (ADR-056).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record WarMachineLost(HeroId Hero, Battles.WarMachineSlot Slot) : IEvent;

/// <summary>A hero handed a war machine to another hero of its player in their exchange (ADR-070); an offensive machine becomes the receiver's town's kind.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record WarMachineGiven(HeroId From, HeroId To, Battles.WarMachineSlot Slot) : IEvent;

/// <summary>
/// The two heroes of an open exchange are back as they stood when it opened (HXS-5, ADR-407): their armies (each changed one also announced by
/// <see cref="ArmyChanged"/> or <see cref="GarrisonChanged"/>), war machines and artifacts.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record ExchangeReverted(HeroId Hero, HeroId Other) : IEvent;

/// <summary>The owner set how the hero's army stands when a battle starts (ADR-462).</summary>
[SeenBy(Audience.Owner)]
public sealed record HeroFormationChanged(HeroId Hero, PlayerId Owner, Heroes.ArmyFormation Formation) : IEvent;

/// <summary>A hero was hired in a town's tavern and stands at its entrance (ADR-060).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroHired(MapObjectId Town, HeroId Hero, HeroTypeId Definition) : IEvent;

/// <summary>
/// The owner dismissed the hero (HXS-10, ADR-407): it left the game with its army, war machines and artifacts, from the map or from the
/// garrison of <paramref name="Town"/> (whose troops stay). The views follow it as they follow a hero's defeat. Its owner, and whoever saw the
/// hero or the town, are told.
/// </summary>
[SeenBy(Audience.Special)]
public sealed record HeroDismissed(HeroId Hero, PlayerId Owner, MapObjectId? Town) : IEvent;

/// <summary>A hero moved from a town's entrance into its garrison and left the map (ADR-112); its army joined the garrison.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroEnteredGarrison(MapObjectId Town, HeroId Hero) : IEvent;

/// <summary>A town's garrison hero came out onto the entrance at <paramref name="Position"/> with the garrison as its army (ADR-112).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroLeftGarrison(MapObjectId Town, HeroId Hero, MapPosition Position) : IEvent;

/// <summary>A hero bought a war machine at a town's blacksmith (ADR-056) or a War Machine Factory (ADR-068): <paramref name="Seller"/>.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record WarMachineBought(MapObjectId Seller, HeroId Hero, Battles.WarMachineSlot Slot) : IEvent;

/// <summary>A prisoner joined <paramref name="Owner"/> (ADR-068): a hero of <paramref name="Definition"/> at <paramref name="Level"/>, where the prison stood.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroFreed(MapObjectId Prison, HeroId Hero, PlayerId Owner, HeroTypeId Definition, int Level) : IEvent;

/// <summary>
/// A hero reached a level, raised <paramref name="Skill"/> to <paramref name="SkillLevel"/> (null: nothing left to learn)
/// and <paramref name="Stat"/> to <paramref name="StatValue"/>.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroLeveledUp(HeroId Hero, int Level, SkillId? Skill, Heroes.SkillLevel SkillLevel, Heroes.PrimaryStat Stat, int StatValue) : IEvent;

/// <summary>A hero stepped towards another hero of the same owner; an exchange decision follows.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroesMet(HeroId Hero, HeroId Other) : IEvent;

/// <summary>
/// A hero attacked an enemy hero. <paramref name="IsAmbush"/>: the attacker could not see the defender
/// (refog). The battle itself follows (<see cref="BattleStarted"/>), unless the defender has no army.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record BattleTriggered(HeroId Attacker, HeroId Defender, bool IsAmbush) : IEvent;

/// <summary>A hero cast an adventure spell (ADR-120): it paid <paramref name="Cost"/> mana and 500 movement points; what the spell does follows.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record AdventureSpellCast(HeroId Hero, Common.SpellId Spell, MapPosition? Target, int Cost, int Mana, int MovementPoints) : IEvent;

/// <summary>
/// An area around <paramref name="Center"/> was revealed for <paramref name="Owner"/> (View Terrain, ADR-120; a map event's reveal): already
/// explored when published (<c>IFogRevealer</c>, ADR-214).
/// </summary>
[SeenBy(Audience.Owner)]
public sealed record AreaRevealed(PlayerId Owner, MapPosition Center, int Radius) : IEvent;

/// <summary>Distant Vision: the other players' heroes and the neutral stacks within <paramref name="Radius"/> of the cell looked at.</summary>
[SeenBy(Audience.Owner)]
public sealed record ArmiesSighted(HeroId Hero, PlayerId Owner, MapPosition Center, int Radius, IReadOnlyList<Magic.ShownArmy> Armies) : IEvent;

/// <summary>Detect Magic: the map objects within <paramref name="Radius"/> of the hero and what they hold.</summary>
[SeenBy(Audience.Owner)]
public sealed record MagicDetected(HeroId Hero, PlayerId Owner, MapPosition Center, int Radius, IReadOnlyList<Magic.DetectedObject> Objects) : IEvent;

/// <summary>
/// Grave Whisper: the hero's next victory this week raises <paramref name="Percent"/> % more with Necromancy (its status came just before);
/// at rank III <paramref name="Guards"/> are the neutral stacks within 10 cells with their numbers (empty below).
/// </summary>
[SeenBy(Audience.Owner)]
public sealed record GravesMarked(HeroId Hero, PlayerId Owner, int Percent, IReadOnlyList<Magic.ShownArmy> Guards) : IEvent;

/// <summary>Ledger of Ages: next week's event and the enemy heroes' armies it reads.</summary>
[SeenBy(Audience.Owner)]
public sealed record LedgerRead(HeroId Hero, PlayerId Owner, Magic.LedgerReport Report) : IEvent;

/// <summary>Eavesdrop: an enemy town's screen, read-only.</summary>
[SeenBy(Audience.Owner)]
public sealed record TownOverheard(HeroId Hero, PlayerId Owner, Magic.TownIntel Town) : IEvent;
