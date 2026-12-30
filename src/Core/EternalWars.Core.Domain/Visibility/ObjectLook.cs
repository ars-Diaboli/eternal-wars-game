using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Visibility;

/// <summary>
/// What the adventure map shows of an object beyond its definition, place, flag and lie, as it was when noticed (ADR-541): a monster's creature
/// (the figure it stands as, the name in its caption) or a random monster's tier, a town's name and whether it is a random town, a dwelling's
/// creature. A monster's count only where the viewer may know it: a view without a viewer (the editor), never a player's memory. Worked out from
/// the live object (<see cref="KnownObject.Of"/>), so a view draws a remembered object and its caption without reading the live one; the text is
/// <see cref="Presentation.MapCaptions"/>'.
/// </summary>
/// <param name="Creature">A monster's creature (none while it is a random one), a dwelling's.</param>
/// <param name="RandomTier">A random monster's tier (0: any), until the game draws its creature.</param>
/// <param name="Count">A monster's count, where the viewer may know it.</param>
/// <param name="Name">A town's name.</param>
/// <param name="IsRandom">A random town, whose type only shows it until the game draws one.</param>
public readonly record struct ObjectLook(CreatureId? Creature, int? RandomTier, int? Count, string? Name, bool IsRandom)
{
    /// <summary>Whether the mine had defenders when last seen, for route planning (ADR-599).</summary>
    public bool MineGuarded { get; init; }

    /// <summary>Coarse courtyard growth as last seen. Never includes available recruits (ADR-645).</summary>
    public byte Courtyard { get; init; }

    /// <summary>Last visible fortifications, from an unwalled settlement (0) to a castle (3).</summary>
    public byte FortLevel { get; init; }

    /// <summary>The artifact last seen on this tile. Unresolved random pickups have only a tier.</summary>
    public ArtifactId? Artifact { get; init; }

    /// <summary>What the map shows of <paramref name="mapObject"/> now; a monster's count only when <paramref name="counts"/>.</summary>
    internal static ObjectLook Of(MapObject mapObject, bool counts) => mapObject switch
    {
        MonsterGuard { RandomTier: { } tier } monster => new(null, tier, counts ? monster.Count : null, null, false),
        MonsterGuard monster => new(monster.Creature, null, counts ? monster.Count : null, null, false),
        Mine { Guard: not null } => new() { MineGuarded = true },
        Town town => new(null, null, null, town.Name, town.IsRandom)
        {
            Courtyard = Presentation.MapReactions.Courtyard(town),
            FortLevel = (byte)Math.Clamp(town.Level(BuiltInBuildings.Fort), 0, 3),
        },
        ArtifactPickup pickup => new() { Artifact = pickup.Artifact },
        CreatureDwelling dwelling => new(dwelling.Creature, null, null, null, false),
        _ => default,
    };
}
