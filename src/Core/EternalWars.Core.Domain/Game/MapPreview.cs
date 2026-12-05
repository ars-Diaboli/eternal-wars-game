using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// A player of a <see cref="MapPreview"/>: its slot, as the map sets it. <see cref="TownOpen"/>: the map leaves the player's faction open (a random
/// town of its own, or a hero placeholder and no town), to be picked among <see cref="Factions"/>; otherwise <see cref="TownType"/> is the type of
/// its first town (null without a town). <see cref="Hero"/>: the hero the player starts with, which the new-game screen shows and does not let
/// the player change; null without a hero.
/// </summary>
public sealed record MapPreviewPlayer(
    PlayerId Id, string Name, int Colour, bool IsHuman, TeamId Team, bool TownOpen, Common.TownTypeId? TownType, IReadOnlyList<Common.TownTypeId> Factions,
    MapPreviewHero? Hero = null);

/// <summary>
/// A player's starting hero on a <see cref="MapPreview"/>: its name and the roster hero whose portrait it shows (null = none), or a placeholder
/// (ADR-126), which becomes a random hero of the player's faction when the game starts.
/// </summary>
public sealed record MapPreviewHero(string Name, Common.HeroTypeId? Portrait, bool Placeholder);

/// <summary>
/// What the new-game screen shows of a hand-made map before the game is set up (ADR-201): its size, description, players and the rules that change
/// the setup. Taken once from the map as loaded and kept (P27), so choosing the map again does not load it again.
/// </summary>
public sealed record MapPreview(
    int Width,
    int Height,
    int Levels,
    string Description,
    IReadOnlyList<MapPreviewPlayer> Players,
    bool TeamsLocked,
    int? MinTeams,
    int? MaxTeams,
    Difficulty? Difficulty,
    bool Arena,
    bool Tournament,
    IReadOnlyList<PlayerId> StartZoneOwners)
{
    /// <summary>The preview of a map loaded and not started.</summary>
    public static MapPreview Of(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new MapPreview(
            state.Map.Width,
            state.Map.Height,
            state.Map.Levels,
            state.Map.Description,
            [.. state.Players.Select(p => PlayerOf(state, p.Id))],
            state.TeamsLocked,
            state.MinTeams,
            state.MaxTeams,
            state.Rules.Difficulty,
            state.Rules.Arena,
            state.Rules.Tournament,
            [.. state.Map.StartZoneOwners]);
    }

    private static MapPreviewPlayer PlayerOf(GameState state, PlayerId id)
    {
        var player = state.GetPlayer(id);
        var towns = state.ObjectsOf<Town>().Where(t => t.Owner == id).OrderBy(t => t.Id.Value).ToList();
        var open = towns.Any(t => t.IsRandom) || (towns.Count == 0 && state.HeroesOf(id).Any(h => h.IsPlaceholder));
        return new MapPreviewPlayer(
            id, player.Name, player.Colour, player.IsHuman, player.Team, open, open ? null : towns.FirstOrDefault()?.TownType,
            PlayerFactions.Allowed(player), StartingHero(state, id));
    }

    /// <summary>The player's first hero on the map (by id); null without one.</summary>
    private static MapPreviewHero? StartingHero(GameState state, PlayerId id) =>
        state.HeroesOf(id).OrderBy(h => h.Id.Value).FirstOrDefault() is { } hero
            ? new MapPreviewHero(hero.Name, hero.IsPlaceholder ? null : hero.PortraitHero, hero.IsPlaceholder)
            : null;
}
