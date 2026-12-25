using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Domain.Info.InfoSheets;

namespace EternalWars.Core.Domain.Info;

/// <summary>
/// What the adventure map says about the thing under the pointer (ADR-309, ADR-755). <see cref="Name"/> is the status bar's subject;
/// <see cref="Status"/> its detail: what it gives ("+2 ore a day", for its owner "Yours: +2 ore a day"), "Owner: Red" for another player's
/// hero, town or garrison, or the day a thing under the fog was last seen. <see cref="Holder"/> is the other player whom the hover card names,
/// where the status tells something else: who holds what gives something, and under the fog who held it when it was last seen.
/// </summary>
public sealed record MapDescription(string Name, string? Holder, string? Status)
{
    /// <summary>Whether the map shows a hover card for it: only to name the other player who holds it.</summary>
    public bool HasCard => Holder is not null;

    /// <summary>The hover card's lines: the name and the owner; none without a card.</summary>
    public IReadOnlyList<string> CardLines => Holder is { } holder ? [Name, OwnerLine(holder)] : [];

    /// <summary>How the card and the status bar name another player as the owner.</summary>
    internal static string OwnerLine(string holder) => Texts.Line("info.owner", ("player", holder));
}

/// <summary>The <see cref="MapDescription"/>s of map cells, as the viewing player may know them (the information window's rules, ADR-154).</summary>
public static class MapDescriptions
{
    /// <summary>
    /// What <paramref name="viewer"/> is told about <paramref name="cell"/>: a hero it sees there, else the object covering the cell (live while
    /// in sight, as last seen under the fog), else the ground. Null for a cell the player has not explored.
    /// </summary>
    public static MapDescription? At(GameState state, PlayerId viewer, MapPosition cell)
    {
        ArgumentNullException.ThrowIfNull(state);
        switch (Pointed(state, viewer, cell))
        {
            case null:
                return null;
            case { Hero: { } hero }:
                return new MapDescription(hero.Name, null,
                    hero.Owner == viewer ? Texts.Line("map.your-hero") : MapDescription.OwnerLine(state.GetPlayer(hero.Owner).Name));
            case { Live: { } live }:
                return Of(state, viewer, live);
            case { Remembered: { } known }:
                return new MapDescription(Presentation.MapCaptions.Name(known, state.Creatures),
                    known.Owner is { } then && then != viewer ? state.GetPlayer(then).Name : null,
                    known.LastSeenDay is { } day ? Texts.Line("map.last-seen", ("day", day)) : Texts.Line("info.last-seen-here"));
            default:
                var ground = MapCell(state, viewer, cell, detailed: false)!;
                return new MapDescription(ground.Title, null, (ground.Lines is [var first, ..] ? first.Text : null));
        }
    }

    /// <summary>A map object <paramref name="viewer"/> sees now.</summary>
    public static MapDescription Of(GameState state, PlayerId viewer, MapObject mapObject)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(mapObject);
        if (mapObject is not IFlaggable flaggable)
        {
            var sheet = MapObject(state, viewer, mapObject, detailed: false);
            return new MapDescription(sheet.Title, null, (sheet.Lines is [var first, ..] ? first.Text : null));
        }

        var name = mapObject is Town town ? town.Name : mapObject.Definition.Name;
        var gives = mapObject switch
        {
            Mine mine => Texts.Line("map.mine", ("amount", mine.DailyYield), ("resource", mine.Resource.NameInSentence())),
            CreatureDwelling dwelling => Recruits(state, viewer, dwelling),
            ResourceProvider => Texts.Line("map.this-week", ("income", ResourceProviderRules.DescribeWeek(mapObject.Definition, state.Date))),
            _ => null,
        };

        return flaggable.Owner switch
        {
            null => new MapDescription(name, null, gives ?? Texts.Line("map.unowned")),
            { } own when own == viewer => new MapDescription(name, null, gives is null ? Texts.Line("map.yours") : Texts.Line("map.yours-gives", ("gives", gives))),
            { } other when gives is null => new MapDescription(name, null, MapDescription.OwnerLine(state.GetPlayer(other).Name)),
            { } other => new MapDescription(name, state.GetPlayer(other).Name, gives),
        };
    }

    /// <summary>A dwelling's "Recruits Footman"; its owner reads how many wait instead.</summary>
    private static string Recruits(GameState state, PlayerId viewer, CreatureDwelling dwelling)
    {
        var creature = state.Creatures.Get(dwelling.Creature).Name;
        return dwelling.Owner == viewer
            ? Texts.Line("map.dwelling-waiting", ("count", dwelling.Available ?? 0), ("creature", creature))
            : Texts.Line("map.dwelling", ("creature", creature));
    }
}
