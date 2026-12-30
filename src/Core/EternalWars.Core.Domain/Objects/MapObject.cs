using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// An object placed on the adventure map. <see cref="Position"/> is the top-left tile of the
/// definition's <see cref="Footprint"/>; heroes interact by stepping onto <see cref="VisitPosition"/>.
/// One subclass per <see cref="MapObjectKind"/> holds the mutable, per-instance state.
/// </summary>
public abstract class MapObject
{
    protected MapObject(MapObjectId id, MapObjectDefinition definition, MapPosition position, MapObjectKind expectedKind, Orientation orientation = default)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.Kind != expectedKind)
        {
            throw new ArgumentException(
                $"Definition '{definition.Id}' is a {definition.Kind}, expected {expectedKind}.", nameof(definition));
        }

        Id = id;
        Definition = definition;
        Position = position;
        Orientation = orientation;
    }

    public MapObjectId Id { get; }

    public MapObjectDefinition Definition { get; private protected set; }

    public MapObjectKind Kind => Definition.Kind;

    private string? _name;

    /// <summary>The longest an object's name may be, in characters.</summary>
    public const int NameLength = 60;

    /// <summary>
    /// Whether a trimmed name may be an object's (ADR-257): 1 to <see cref="NameLength"/> characters and not only digits, since a number where an
    /// object is asked for is its id (<see cref="ObjectNames"/>).
    /// </summary>
    public static bool IsFitName(string name) =>
        name is { Length: > 0 and <= NameLength } && !name.All(char.IsAsciiDigit);

    /// <summary>
    /// The object's name (ADR-257): one the author gave it, shown wherever the editor, the map events and the conditions name the object (they
    /// still refer to it by id); null = none. A town always has one, its definition's by default.
    /// </summary>
    public virtual string? Name => _name;

    /// <summary>The name as the map file keeps it: null when the author gave none (a town named as its definition).</summary>
    public virtual string? GivenName => _name;

    /// <summary>Sets the name, trimmed; blank or null = none (a town: its definition's).</summary>
    internal virtual void Rename(string? name) => _name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();

    /// <summary>
    /// Names an object that is being built and is not on a map yet (the map format and stamps read names this way, ADR-257); returns the object.
    /// An object on a map is renamed through <c>MapEditorSession</c>.
    /// </summary>
    public MapObject WithName(string? name)
    {
        Rename(name);
        return this;
    }

    /// <summary>The object as the editor and the map events name it: its name, else "the (definition) at x, y".</summary>
    public string Label => Name ?? $"the {Definition.Name} at {VisitPosition.X}, {VisitPosition.Y}";

    /// <summary>The object's top-left tile; it changes only through the game's map index, which moves the object's cells with it (ADR-451).</summary>
    public MapPosition Position { get; private set; }

    /// <summary>The definition's cells as this instance uses them, including its entrance.</summary>
    public Footprint Footprint => Definition.Footprint.Oriented(Orientation);

    public Orientation Orientation { get; private set; }

    /// <summary>Set up an unplaced object. A placed object turns only through the map index.</summary>
    public MapObject WithOrientation(Orientation orientation)
    {
        if (!Definition.Allows(orientation))
            throw new ArgumentException($"Unsupported orientation for {Definition.Id}.", nameof(orientation));
        Orientation = orientation;
        return this;
    }

    internal void Relocate(MapPosition position, Orientation? orientation, MapIndex index)
    {
        Position = position;
        Orientation = orientation ?? Orientation;
    }

    public MapPosition VisitPosition => Position.Offset(Footprint.VisitOffset.Dx, Footprint.VisitOffset.Dy);

    public IEnumerable<(MapPosition Position, FootprintCell Cell)> OccupiedCells() =>
        Footprint.OccupiedCells.Select(c => (Position.Offset(c.Dx, c.Dy), c.Cell));

    /// <summary>Whether stepping onto the entrance ends a route: its kind's entry says (<see cref="MapObjectKinds.EndsRoute"/>).</summary>
    public bool EndsRoute => MapObjectKinds.EndsRoute(Kind);

    /// <summary>The object whose entrance a visit teleports the hero to, if this is a usable gate.</summary>
    public virtual MapObjectId? TeleportTarget => null;

    /// <summary>Who collected the object's reward and when, for its <see cref="MapObjectDefinition.VisitScope"/> (ADR-068).</summary>
    public VisitLog Visits { get; private set; } = new();

    /// <summary>Visible object data for a remote player. Never mutate the live object while projecting it.</summary>
    public MapObject ForViewer(GameState state, PlayerId viewer)
    {
        if (this is not (Towns.Town or PandorasBox or MonsterGuard or CreatureBank or Mine { Guard: not null } or CreatureDwelling { Guard: not null }
            or Obelisk or Cartographer or Sphinx) && !Visits.IsSpent)
        {
            return this;
        }

        var copy = CopyForViewer(viewer);
        copy.Orientation = Orientation;
        copy.Visits = Visits.ForViewer(state, viewer, Definition.VisitScope);
        if (copy is Towns.Town town && town.Owner != viewer)
        {
            town.GarrisonHero = town.GarrisonHero?.ForViewer(viewer);
            town.SetGuildSpells(new Dictionary<int, IReadOnlyList<Common.SpellId>>());
            town.SetSchoolSpells(new Dictionary<Common.TownTypeId, IReadOnlyList<Common.SpellId>>());
            town.FixedGuildSpells = [];
        }
        else if (copy is PandorasBox box)
        {
            box.Contents = BoxContents.Empty;
            box.HiddenGuard = box.IsGuarded;
            box.Guard = [];
            box.Message = null;
            box.Event = null;
        }
        else if (copy is Mine { Guard: { } mineGuard } mine)
        {
            mine.Guard = mineGuard with { Count = null };
        }
        else if (copy is CreatureDwelling { Guard: { } dwellingGuard } dwelling)
        {
            dwelling.Guard = dwellingGuard with { Count = null };
        }
        else if (copy is CreatureBank bank)
        {
            bank.HiddenGuard = bank.IsGuarded;
            bank.Guard = [];
            bank.Reward = default;
            bank.RewardArtifact = null;
            bank.MoreArtifacts = [];
        }
        else if (copy is MonsterGuard monster)
        {
            monster.Count = null;
            monster.Disposition = GuardDisposition.Aggressive;
            monster.NeverFlees = false;
        }

        return copy;
    }

    // These sites have private data outside the ordinary visit log. A shallow clone would
    // share their player sets with the host. A sphinx's options travel only in its question.
    private MapObject CopyForViewer(PlayerId viewer)
    {
        switch (this)
        {
            case Obelisk obelisk:
                var puzzle = new Obelisk(Id, Definition, Position);
                if (obelisk.WasVisitedBy(viewer))
                {
                    puzzle.Visit(viewer);
                }

                return puzzle.WithName(GivenName);
            case Cartographer cartographer:
                var shop = new Cartographer(Id, Definition, Position);
                if (cartographer.Buyers.Contains(viewer))
                {
                    shop.Sell(viewer);
                }

                return shop.WithName(GivenName);
            case Sphinx:
                return new Sphinx(Id, Definition, Position).WithName(GivenName);
            default:
                return (MapObject)MemberwiseClone();
        }
    }

    /// <summary>Whether <paramref name="hero"/> may collect the reward now (the visit itself always happens).</summary>
    public bool CanCollect(HeroId hero, GameDate date) => Visits.CanCollect(Definition.VisitScope, hero, date);

    public override string ToString() => $"{Definition.Name} {Id} at {Position}";

    /// <summary>
    /// A pickup is collected from a neighbouring cell (ADR-801). Only Area stacks defend it (ADR-065).
    /// </summary>
    public bool IsPickup => Definition.IsPickup;

    /// <summary>
    /// Whether stepping onto the entrance means a fight for a hero of <paramref name="visitor"/> (it then needs an army): a guard of its own, a
    /// garrison, a defended town.
    /// </summary>
    public virtual bool IsDefendedAgainst(GameState state, PlayerId visitor) => false;

    /// <summary>
    /// The object's own state for <see cref="GameStateDigest"/>; every kind says it, "" for none, so new state cannot be left out by mistake.
    /// The text is part of recorded digests: changing it breaks older replays.
    /// </summary>
    internal abstract string DigestState();

    /// <summary>Creates an instance of the right subclass with default per-instance values (<see cref="MapObjectKinds"/>).</summary>
    public static MapObject Create(MapObjectId id, MapObjectDefinition definition, MapPosition position) =>
        MapObjectKinds.Get(definition.Kind).Create(id, definition, position);
}

/// <summary>
/// An object a player can own (towns, mines, map dwellings, resource providers, map garrisons): it flies the owner's flag and watches its
/// surroundings for them. Its owner changes only through <see cref="Ownership.SetOwner"/>, which publishes the one event of it.
/// </summary>
public interface IFlaggable
{
    /// <summary>The player who owns it; null = neutral.</summary>
    PlayerId? Owner { get; internal set; }

    /// <summary>How far around its entrance (a town: its middle) the object reveals and watches for its owner.</summary>
    int ScoutingRadius { get; }
}

/// <summary>
/// Picked up on visit: resources go to the hero's owner and the pile disappears. An amount the map leaves open (null) is rolled in
/// <see cref="AmountRange"/> when the game starts (ADR-068).
/// </summary>
public sealed class ResourcePile(MapObjectId id, MapObjectDefinition definition, MapPosition position, int? amount = null)
    : MapObject(id, definition, position, MapObjectKind.ResourcePile)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"amount {Amount}";

    public ResourceType Resource => Definition.Resource!.Value;

    /// <summary>The fixed amount; null until the game starts when the map leaves it open.</summary>
    public int? Amount { get; internal set; } = amount;

    /// <summary>The range an open amount is rolled in: 5–10 lumber or ore, 3–7 of a magic resource, 500–1000 gold in steps of <see cref="GoldStep"/>.</summary>
    public static (int Min, int Max) AmountRange(ResourceType resource) => resource switch
    {
        ResourceType.Gold => (500, 1000),
        ResourceType.Lumber or ResourceType.Ore => (5, 10),
        _ => (3, 7),
    };

    public const int GoldStep = 100;

    /// <summary>Rolls an open amount from <see cref="AmountRange"/>.</summary>
    internal static int Roll(ResourceType resource, GameRandom random)
    {
        var (min, max) = AmountRange(resource);
        return resource == ResourceType.Gold ? random.NextInclusive(min / GoldStep, max / GoldStep) * GoldStep : random.NextInclusive(min, max);
    }
}

/// <summary>
/// Flagged by the visiting hero's owner; produces <see cref="DailyYield"/> for its owner every turn.
/// An optional <see cref="Guard"/> must be beaten before the first flagging (ADR-034); afterwards any hero
/// re-flags the mine by visiting it.
/// </summary>
public sealed class Mine(MapObjectId id, MapObjectDefinition definition, MapPosition position, PlayerId? owner = null, GuardStack? guard = null)
    : MapObject(id, definition, position, MapObjectKind.Mine), IFlaggable, IBattleGuard
{
    /// <inheritdoc/>
    GuardOutcome IBattleGuard.Survived() => new SiteGuardSurvives(this);

    /// <inheritdoc/>
    GuardOutcome IBattleGuard.Defeated() => new MineGuardBeaten(this);

    /// <inheritdoc/>
    internal override string DigestState() => $"owner {Owner?.Value} guard {Guard}";

    /// <inheritdoc/>
    public override bool IsDefendedAgainst(GameState state, PlayerId visitor) => Guard is not null;

    /// <summary>Owned mines reveal and watch a small area around them.</summary>
    public const int MineScoutingRadius = 2;

    public int ScoutingRadius => MineScoutingRadius;

    public ResourceType Resource => Definition.Resource!.Value;

    public int DailyYield => Definition.DailyYield;

    public PlayerId? Owner { get; internal set; } = owner;

    PlayerId? IFlaggable.Owner { get => Owner; set => Owner = value; }

    public GuardStack? Guard { get; internal set; } = guard;
}

/// <summary>A guarding creature stack; a null <see cref="Count"/> is rolled from the tier range at game start.</summary>
public sealed record GuardStack(Common.CreatureId Creature, int? Count = null);

/// <summary>Gold or experience a chest offers.</summary>
public sealed record ChestValues(int Gold, int Experience);

/// <summary>
/// On visit the hero chooses between gold and experience; then the chest disappears. The contents are rolled when the chest is
/// opened (<see cref="Odds"/>, ADR-068): a gold-or-experience tier, or now and then a Minor artifact, unless the map author fixed the values.
/// </summary>
public sealed class TreasureChest(MapObjectId id, MapObjectDefinition definition, MapPosition position, ChestValues? fixedValues = null)
    : MapObject(id, definition, position, MapObjectKind.TreasureChest)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"fixed {FixedValues}";

    /// <summary>The owner's table (ADR-068, replacing ADR-039's three equal tiers): weight and values; null values = a Minor artifact instead.</summary>
    public static IReadOnlyList<(int Weight, ChestValues? Values)> Odds { get; } =
        [(30, new(1000, 500)), (30, new(1500, 1000)), (25, new(2000, 1500)), (10, new(2500, 2000)), (5, null)];

    /// <summary>The gold-or-experience tiers of <see cref="Odds"/>.</summary>
    public static IReadOnlyList<ChestValues> RollTable { get; } = [.. Odds.Select(o => o.Values).OfType<ChestValues>()];

    /// <summary>Values chosen by the map author; null = rolled with the game RNG on opening.</summary>
    public ChestValues? FixedValues { get; internal set; } = fixedValues;
}

/// <summary>
/// An artifact lying on the map (ADR-061). A hero collects it into their backpack from a neighbouring tile (nothing happens when that is
/// full). <see cref="Artifact"/> null is rolled from the definition's tier when the game starts.
/// </summary>
public sealed class ArtifactPickup(MapObjectId id, MapObjectDefinition definition, MapPosition position, Common.ArtifactId? artifact = null)
    : MapObject(id, definition, position, MapObjectKind.Artifact)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"artifact {Artifact}";

    public Common.ArtifactId? Artifact { get; internal set; } = artifact;

    public Artifacts.ArtifactTier Tier => Definition.ArtifactTier ?? Artifacts.ArtifactTier.Minor;
}

/// <summary>How many base creatures guard a neutral map dwelling of a tier when the game starts (ADR-068): tiers 1 and 2 are unguarded.</summary>
public static class DwellingGuards
{
    public static int? Count(int tier) => tier switch
    {
        3 => 9,
        4 => 6,
        5 => 3,
        _ => null,
    };
}

/// <summary>
/// A dwelling of one creature line on the adventure map (ADR-054). It grows by the creature's weekly growth every Monday,
/// owned or not. A hero visits from beside the dwelling to recruit and flag it for the visitor's owner, whose
/// towns with a caravan may then hire from it. <see cref="Available"/> null = one week's growth, filled when the game starts.
/// </summary>
public sealed class CreatureDwelling(
    MapObjectId id, MapObjectDefinition definition, MapPosition position,
    Common.CreatureId? creature = null, PlayerId? owner = null, int? available = null)
    : MapObject(id, creature is { } line ? BuiltInMapObjects.DwellingFor(definition, line) : definition, position, MapObjectKind.Dwelling), IFlaggable, IBattleGuard
{
    /// <inheritdoc/>
    GuardOutcome IBattleGuard.Survived() => new SiteGuardSurvives(this);

    /// <inheritdoc/>
    GuardOutcome IBattleGuard.Defeated() => new DwellingGuardBeaten(this);

    /// <inheritdoc/>
    internal override string DigestState() => $"{Creature} owner {Owner?.Value} available {Available}" + (Guard is { } g ? $" guard {g}" : "");

    /// <inheritdoc/>
    public override bool IsDefendedAgainst(GameState state, PlayerId visitor) => Guard is not null;

    /// <summary>Owned dwellings reveal and watch a small area around them, like mines.</summary>
    public const int DwellingScoutingRadius = 2;

    public int ScoutingRadius => DwellingScoutingRadius;

    private static readonly Footprint WalkOnLayout = new(["BBB", "BVB"]);

    /// <summary>Old command logs depend on both the tile the hero stood on and the blocked column to its right.</summary>
    internal void RestoreRecordedLayout(GameState state)
    {
        if (Definition.Id != BuiltInMapObjects.Dwelling || (!BuiltInMapObjects.IsSmallDwelling(Definition) && Footprint.Rows is not ["BBB", "BAB"]))
            return;

        var walkOn = state.TravelVersion <= GameStateDigest.SeventhVersion;
        // Version 8 introduced adjacent visits everywhere, but only these four lines used two columns.
        if (!walkOn && (!BuiltInMapObjects.IsSmallDwelling(Definition) || Creature.Value is
            Creatures.BuiltInCreatures.Footman or Creatures.BuiltInCreatures.Pikeman or Creatures.BuiltInCreatures.Zealot or Creatures.BuiltInCreatures.Archer))
            return;

        var index = state.RemoveObject(this);
        Definition = walkOn ? Definition with { Footprint = WalkOnLayout } : BuiltInMapObjects.FullDwelling(Definition);
        state.AddObject(this, index);
    }

    /// <summary>A remembered recruit can be on a wider site in a game resumed from an older recording.</summary>
    internal void RecallRecruit(CreatureId recruit)
    {
        var remembered = Definition;
        Creature = recruit;
        Definition = remembered;
    }

    /// <summary>The base creature recruited here. Remove the dwelling from the map index before switching to a line with a different footprint.</summary>
    public Common.CreatureId Creature
    {
        get;
        internal set
        {
            Definition = BuiltInMapObjects.DwellingFor(Definition, value);
            field = value;
        }
    } = creature ?? MonsterGuard.DefaultCreature;

    public PlayerId? Owner { get; internal set; } = owner;

    PlayerId? IFlaggable.Owner { get => Owner; set => Owner = value; }

    public int? Available { get; internal set; } = available;

    /// <summary>
    /// The neutral guard that must be beaten before the first flagging (ADR-068): set when the game starts for an unowned dwelling of tier 3–5
    /// (<see cref="DwellingGuards"/>), gone once beaten. Not map data.
    /// </summary>
    public GuardStack? Guard { get; internal set; }
}

/// <summary>
/// A marketplace on the adventure map (ADR-067). It has no owner and no per-instance state: a hero on its entrance lets its
/// owner trade at a fixed rate (<see cref="Economy.MarketplaceRules.MapRate"/>), whatever towns the player has.
/// </summary>
public sealed class Marketplace(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.Marketplace)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}

/// <summary>How a neutral stack reacts to a hero (HoMM3 dispositions, deterministic thresholds, ADR-040).</summary>
public enum GuardDisposition
{
    Compliant,
    Friendly,
    Aggressive,
    Hostile,
    Savage,
}

/// <summary>How a neutral stack guards the eight tiles around it; set per stack (ADR-040, ADR-065).</summary>
public enum GuardMode
{
    /// <summary>HoMM3, the general-purpose default: entering a tile next to the monster starts the fight, but pickups there can be taken from outside.</summary>
    Classic,

    /// <summary>For treasure guards: the whole 3×3 area is guarded; any interaction inside it, pickups included, starts the fight.</summary>
    Area,
}

/// <summary>
/// A neutral creature stack on the adventure map. Its tile is the entrance (attack it by stepping on it) and it
/// guards the eight tiles around it as its own <see cref="Mode"/> says (ADR-065).
/// </summary>
public sealed class MonsterGuard(
    MapObjectId id,
    MapObjectDefinition definition,
    MapPosition position,
    Common.CreatureId? creature = null,
    int? count = null,
    GuardDisposition disposition = GuardDisposition.Aggressive,
    bool neverFlees = false,
    GuardMode mode = GuardMode.Classic,
    int? randomTier = null)
    : MapObject(id, definition, position, MapObjectKind.Monster), IBattleGuard
{
    /// <inheritdoc/>
    GuardOutcome IBattleGuard.Survived() => new MonsterSurvives(this);

    /// <inheritdoc/>
    GuardOutcome IBattleGuard.Defeated() => new MonsterBeaten(this);

    /// <inheritdoc/>
    internal override string DigestState() => $"{Creature}:{Count} {Disposition}";

    public const string DefaultCreature = Creatures.BuiltInCreatures.Wolf;

    public Common.CreatureId Creature { get; internal set; } = creature ?? MonsterGuard.DefaultCreature;

    /// <summary>Null until rolled at game start from the creature's tier range.</summary>
    public int? Count { get; internal set; } = count;

    public GuardDisposition Disposition { get; internal set; } = disposition;

    public bool NeverFlees { get; internal set; } = neverFlees;

    /// <summary>Whether pickups next to this stack can be taken from outside (Classic) or start the fight too (Area).</summary>
    public GuardMode Mode { get; internal set; } = mode;

    /// <summary>
    /// A random monster (ADR-126): 0 = any tier, 1–7 = that tier; <see cref="Creature"/> is drawn when the game starts
    /// (<see cref="Game.PlaceholderRules"/>) and until then only shows it. Null = the creature as placed.
    /// </summary>
    public int? RandomTier { get; internal set; } = randomTier;

    /// <summary>Tiles guarded besides its own (the 8 neighbours on the same level).</summary>
    public IEnumerable<MapPosition> GuardedTiles()
    {
        foreach (var direction in DirectionExtensions.All)
        {
            yield return Position.Step(direction);
        }
    }
}

/// <summary>
/// One end of a linked pair: teleports the visiting hero to the entrance of <see cref="LinkedGate"/>.
/// Subterranean gates (across levels) and two-way monoliths (same level) are definitions of this kind.
/// </summary>
public sealed class TwoWayGate(MapObjectId id, MapObjectDefinition definition, MapPosition position, MapObjectId? linkedGate = null)
    : MapObject(id, definition, position, MapObjectKind.TwoWayGate)
{
    /// <inheritdoc/>
    internal override string DigestState() => LinkedGate?.ToString() ?? "";

    public MapObjectId? LinkedGate { get; internal set; } = linkedGate;

    public override MapObjectId? TeleportTarget => LinkedGate;
}

/// <summary>Teleports the visiting hero to <see cref="Exit"/>; there is no way back through it.</summary>
public sealed class OneWayGateEntrance(MapObjectId id, MapObjectDefinition definition, MapPosition position, MapObjectId? exit = null)
    : MapObject(id, definition, position, MapObjectKind.OneWayGateEntrance)
{
    /// <inheritdoc/>
    internal override string DigestState() => Exit?.ToString() ?? "";

    public MapObjectId? Exit { get; internal set; } = exit;

    public override MapObjectId? TeleportTarget => Exit;
}

/// <summary>Where one-way gates deliver heroes. Visiting it does nothing, so routes may pass over it.</summary>
public sealed class OneWayGateExit(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.OneWayGateExit)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}
