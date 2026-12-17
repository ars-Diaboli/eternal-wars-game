using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The caption the adventure map shows over an object, from what is known of it (<see cref="KnownObject"/>, ADR-541), never from the live object:
/// a monster its creature (a random one "Random monster" and its tier) with its count where the view knows it, a town its name, a dwelling its
/// creature's, the sites a hero visits for what they give their name; pickups, mines, gates, signs and scenery none. Looks only; a table by kind
/// (ADR-469), every kind without a caption falling to its last arm. Its own words are lines of the text table (<c>caption.*</c>, ADR-471).
/// </summary>
public static class MapCaptions
{
    /// <summary>The kinds whose caption is their definition's name.</summary>
    private static readonly HashSet<MapObjectKind> Named =
    [
        MapObjectKind.ResourceProvider, MapObjectKind.Buff, MapObjectKind.Training, MapObjectKind.Observatory, MapObjectKind.HillFort,
        MapObjectKind.TownGate, MapObjectKind.WarMachineFactory, MapObjectKind.Prison, MapObjectKind.CreatureBank, MapObjectKind.DenOfThieves,
        MapObjectKind.AstrologersTower, MapObjectKind.Sanctuary, MapObjectKind.Cartographer, MapObjectKind.ArtifactMerchant,
        MapObjectKind.RefugeeCamp, MapObjectKind.SacrificialAltar, MapObjectKind.Sphinx, MapObjectKind.WitchHut, MapObjectKind.Shrine,
        MapObjectKind.SkillSchool, MapObjectKind.Obelisk, MapObjectKind.CombatPlace, MapObjectKind.SeerHut,
        MapObjectKind.QuestGuard, MapObjectKind.QuestGate, MapObjectKind.Deposit, MapObjectKind.MagiWindow, MapObjectKind.MagiEye,
        MapObjectKind.KeymasterTent, MapObjectKind.BorderPost, MapObjectKind.MapTavern, MapObjectKind.Garrison,
    ];

    /// <summary>Seeing the edge of a building can reveal it before its entrance. Hover only changes range.</summary>
    public static string? ForMap(KnownObject known, GameState state, PlayerId? viewer, bool enabled) =>
        enabled && (viewer is null || state.Fog.IsExplored(viewer.Value, known.VisitPosition))
            ? Of(known, state.Creatures) : null;

    /// <summary>The caption over <paramref name="known"/>, its creatures named from <paramref name="creatures"/>; null for an object without one.</summary>
    public static string? Of(KnownObject known, CreatureCatalog creatures)
    {
        ArgumentNullException.ThrowIfNull(known);
        ArgumentNullException.ThrowIfNull(creatures);
        var look = known.Look;
        var definition = known.Definition;
        return definition.Kind switch
        {
            MapObjectKind.Monster when look.RandomTier is { } tier =>
                (tier == 0 ? Texts.Line("caption.random-monster") : Texts.Line("caption.random-monster.tier", ("tier", N(tier)))) + Count(look),
            MapObjectKind.Monster => Name(known, creatures) + Count(look),
            MapObjectKind.Town => look.IsRandom ? Texts.Line("caption.random-town", ("name", Name(known, creatures))) : Name(known, creatures),
            MapObjectKind.Dwelling when look.Creature is { } creature =>
                creatures.TryGet(creature, out var dwelt) ? Texts.Line("caption.dwelling", ("creature", dwelt.Name)) : creature.Value,
            MapObjectKind.Marketplace => Texts.Line("caption.marketplace"),
            MapObjectKind.Loot => definition.Loot is { } rule && (rule == LootRule.Corpse || LootRules.Vanishes(rule)) ? null : definition.Name,
            var kind when Named.Contains(kind) => definition.Name,
            _ => null,
        };
    }

    /// <summary>
    /// The name of <paramref name="known"/> as it was seen: a town's own name, a monster's creature's (a random one "Random monster"), otherwise its
    /// definition's. The information window and the hover card title a remembered object with it.
    /// </summary>
    public static string Name(KnownObject known, CreatureCatalog creatures)
    {
        ArgumentNullException.ThrowIfNull(known);
        ArgumentNullException.ThrowIfNull(creatures);
        return known.Definition.Kind switch
        {
            MapObjectKind.Town when known.Look.Name is { } name => name,
            MapObjectKind.Monster when known.Look.RandomTier is not null => Texts.Line("caption.random-monster"),
            MapObjectKind.Monster when known.Look.Creature is { } creature => creatures.TryGet(creature, out var found) ? found.Name : creature.Value,
            _ => known.Definition.Name,
        };
    }

    /// <summary>A monster's " ×12" where its count is known, else nothing.</summary>
    private static string Count(ObjectLook look) => look.Count is { } count ? $" ×{N(count)}" : "";

    private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
}
