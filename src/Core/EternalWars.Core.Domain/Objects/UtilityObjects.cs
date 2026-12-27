using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Objects;

/// <summary>A sign post (ADR-068): a visiting hero reads <see cref="Message"/>, set by the map author.</summary>
public sealed class SignPost(MapObjectId id, MapObjectDefinition definition, MapPosition position, string message = "")
    : MapObject(id, definition, position, MapObjectKind.Sign)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";

    public string Message { get; internal set; } = message;
}

/// <summary>An observatory (ADR-068): a visit reveals the terrain within <see cref="Radius"/> tiles of it to the visitor's owner.</summary>
public sealed class Observatory(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.Observatory)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";

    public const int Radius = 20;
}

/// <summary>
/// Scenery (ADR-079, MAP-25): a rock, a tree, a pond, a ruin, a piece of wall… It only blocks; it has no entrance and no data but how it
/// lies (<see cref="Orientation"/>, EDIT-6, ADR-252).
/// </summary>
public sealed class Scenery(MapObjectId id, MapObjectDefinition definition, MapPosition position, Orientation orientation = default)
    : MapObject(id, definition, position, MapObjectKind.Scenery, orientation)
{
    internal override string DigestState() => Orientation.IsNone ? "" : $"turns {Orientation.Turns} mirrored {Orientation.Mirrored}";
}

/// <summary>The Den of Thieves (ADR-079, TOWN-11): every visit shows the whole Thieves' Guild table; nothing is kept.</summary>
public sealed class DenOfThieves(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.DenOfThieves)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}

/// <summary>
/// The Astrologer's Tower (ADR-077, MAP-32): every visit tells next week's event (<see cref="Game.GameState.NextWeekEvent"/>, rolled a week ahead, so
/// what it says comes true; no re-roll). Nothing is kept.
/// </summary>
public sealed class AstrologersTower(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.AstrologersTower)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}

/// <summary>
/// A sanctuary (ADR-079, MAP-28) shelters one visiting hero until the hero moves or visits another site.
/// </summary>
public sealed class Sanctuary(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.Sanctuary)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";

    /// <summary>Whether the hero here is protected by a walk-on or adjacent sanctuary.</summary>
    public static bool Protects(GameState state, MapPosition position) => ShelterAt(state, position) is not null;

    internal static Sanctuary? ShelterAt(GameState state, MapPosition position) =>
        state.ObjectCellAt(position) is { Cell: FootprintCell.Visit, Object: Sanctuary shelter } ? shelter
        : state.HeroAt(position)?.AdjacentVisit is { } id ? state.FindObject(id) as Sanctuary : null;
}

/// <summary>A hill fort (ADR-068) lets a visiting hero upgrade stacks of tiers 1–3, stack by stack, for 150 % of the upgrade price.</summary>
public sealed class HillFort(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.HillFort)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}

/// <summary>A town gate (ADR-068): the visitor picks one of its owner's towns and is moved to its entrance at no movement cost.</summary>
public sealed class TownGate(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.TownGate)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}

/// <summary>A war machine factory (ADR-068) sells a visiting hero its offensive machine, the cart and the tent at the blacksmith's prices.</summary>
public sealed class WarMachineFactory(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.WarMachineFactory)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}

/// <summary>
/// A prison (ADR-068): the hero in it joins the visitor's player, at <see cref="Level"/>, and the prison goes. <see cref="Hero"/> (a roster id) and
/// <see cref="Level"/> left open by the map are drawn when the game starts (<see cref="PrisonRules"/>). The freed hero takes the prison's place.
/// </summary>
public sealed class Prison(MapObjectId id, MapObjectDefinition definition, MapPosition position, Common.HeroTypeId? hero = null, int? level = null)
    : MapObject(id, definition, position, MapObjectKind.Prison)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"prisoner {Hero} level {Level}";

    public Common.HeroTypeId? Hero { get; internal set; } = hero;

    public int? Level { get; internal set; } = level;
}

/// <summary>Hill fort prices (ADR-068, MAP-11).</summary>
public static class HillFortRules
{
    /// <summary>Tiers a hill fort upgrades; tiers 4 and 5 only in towns.</summary>
    public const int MaxTier = 3;

    /// <summary>What an upgrade costs at a hill fort, in per cent of the price difference (<see cref="Cost"/>).</summary>
    public const int CostPercent = 150;

    /// <summary>The creature a stack becomes at a hill fort, or null when it cannot be upgraded there.</summary>
    public static CreatureDefinition? UpgradeOf(CreatureCatalog creatures, Common.CreatureId creature) =>
        creatures.TryGet(creature, out var line) && line.Tier <= MaxTier && line.UpgradesTo is { } upgrade && creatures.TryGet(upgrade, out var upgraded)
            ? upgraded
            : null;

    /// <summary><see cref="CostPercent"/> (150 %) of the price difference, rounded up per resource.</summary>
    public static ResourceSet Cost(CreatureCatalog creatures, CreatureStack stack)
    {
        var upgraded = UpgradeOf(creatures, stack.Creature) ?? throw new ArgumentException($"{stack.Creature} cannot be upgraded at a hill fort.", nameof(stack));
        var difference = (upgraded.Cost - creatures.Get(stack.Creature).Cost) * stack.Count;
        return new ResourceSet(
            Up(difference.Gold), Up(difference.Lumber), Up(difference.Ore), Up(difference.Crystal), Up(difference.Mercury), Up(difference.Sulfur));

        static int Up(int value) => ((value * CostPercent) + 99) / 100;
    }
}

/// <summary>What the town gate's picker shows: an own town, and whether its entrance is free to arrive at.</summary>
public sealed record TownGateOption(MapObjectId Town, string Name, bool Available);

/// <summary>Prison numbers (ADR-068, MAP-5).</summary>
public static class PrisonRules
{
    /// <summary>The levels a prisoner may have, with their odds.</summary>
    public static IReadOnlyList<(int Weight, int Level)> LevelOdds { get; } = [(30, 1), (30, 5), (20, 10), (15, 20), (5, 30)];
}
