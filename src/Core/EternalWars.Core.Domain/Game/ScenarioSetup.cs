using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// The scenario's settings, changed before the game starts only (ADR-451): by map loading, the editor, the generator and game setup
/// (<see cref="GameState.Setup"/>). Every setting is refused once the game started; the values stay the state's.
/// </summary>
public sealed class ScenarioSetup
{
    private readonly GameState _state;

    internal ScenarioSetup(GameState state) => _state = state;

    /// <summary>A player's own hero limit, 1 to 8, or null for the map's (ADR-068).</summary>
    public void SetHeroLimit(PlayerId owner, int? limit)
    {
        Unstarted("Hero limits can only be changed");
        if (limit is < 1 or > ScenarioRules.HeroLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), limit, $"A player may have 1 to {ScenarioRules.HeroLimit} heroes.");
        }

        _state.GetPlayer(owner).MaxHeroes = limit;
    }

    /// <summary>The factions a player may take (ADR-257), null = any; see <see cref="PlayerFactions.Normalize"/>.</summary>
    public void SetFactions(PlayerId owner, IEnumerable<TownTypeId>? factions)
    {
        Unstarted("A player's factions can only be changed");
        _state.GetPlayer(owner).Factions = PlayerFactions.Normalize(factions);
    }

    /// <summary>
    /// Game setup: overrides the map's default teams. Refused when the map locks its teams (story/scenario maps), and when a tournament's two
    /// players would be allies (ADR-366).
    /// </summary>
    public void AssignTeams(IReadOnlyDictionary<PlayerId, TeamId> teams)
    {
        Unstarted("Teams can only be changed");
        if (_state.TeamsLocked)
        {
            throw new InvalidOperationException("This map locks its teams.");
        }

        var after = _state.Players.Select(p => teams.TryGetValue(p.Id, out var team) ? team : p.Team).Distinct().Count();
        if (_state.TeamCountProblem(after) is { } problem)
        {
            throw new InvalidOperationException(problem.Text);
        }

        if (_state.Rules.Tournament && after < 2)
        {
            throw new InvalidOperationException(Texts.Line("refusal.tournament.allies"));
        }

        foreach (var (player, team) in teams)
        {
            _state.GetPlayer(player).Team = team;
        }
    }

    /// <summary>
    /// Game setup (ADR-159): who plays each player, a person (true) or the computer (false), in place of the map's defaults; players not named keep
    /// theirs. Refused for an unknown player, and when nobody would be a person.
    /// </summary>
    public void AssignControllers(IReadOnlyDictionary<PlayerId, bool> humans)
    {
        ArgumentNullException.ThrowIfNull(humans);
        Unstarted("Who plays a player can only be changed");
        if (humans.Keys.Where(p => !_state.HasPlayer(p)).Select(p => (PlayerId?)p).FirstOrDefault() is { } unknown)
        {
            throw new InvalidOperationException($"Unknown player {unknown}.");
        }

        if (!_state.Players.Any(p => humans.TryGetValue(p.Id, out var human) ? human : p.IsHuman))
        {
            throw new InvalidOperationException(Texts.Line("refusal.setup.no-person"));
        }

        foreach (var (player, human) in humans)
        {
            _state.GetPlayer(player).IsHuman = human;
        }
    }

    /// <summary>The team counts allowed at setup (map loading, editor, generator), 2 to 8 each, or null for no limit.</summary>
    public void SetTeamCounts(int? min, int? max)
    {
        Unstarted("The team counts can only be changed");
        if (min is < 2 or > GameState.MaxPlayers || max is < 2 or > GameState.MaxPlayers || (min is { } low && max is { } high && low > high))
        {
            throw new ArgumentOutOfRangeException(nameof(min), $"Team counts go from 2 to {GameState.MaxPlayers}, the fewest not above the most.");
        }

        (_state.MinTeams, _state.MaxTeams) = (min, max);
    }

    /// <summary>Whether game setup may change the teams.</summary>
    public void SetTeamsLocked(bool locked)
    {
        Unstarted("Teams can only be locked");
        _state.TeamsLocked = locked;
    }

    /// <summary>
    /// The highest object id the scenario has given (ADR-522; a map file keeps it when a removed object had it), so no new object takes a removed
    /// one's id. It is never below an id on the map: a lower value changes nothing. One above <see cref="GameState.MaxObjectId"/> is refused.
    /// </summary>
    public void SetHighestObjectId(int highest)
    {
        Unstarted("The highest object id can only be set");
        ArgumentOutOfRangeException.ThrowIfNegative(highest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(highest, GameState.MaxObjectId);
        _state.HighestObjectId = Math.Max(_state.HighestObjectId, highest);
    }

    /// <summary>Restore the hero id counter without letting a missing or stale field lower it.</summary>
    public void SetHighestHeroId(int highest)
    {
        Unstarted("The highest hero id can only be set");
        ArgumentOutOfRangeException.ThrowIfNegative(highest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(highest, GameState.MaxHeroId);
        _state.HighestHeroId = Math.Max(_state.HighestHeroId, highest);
    }

    /// <summary>Buries the Grail at <paramref name="position"/> (the map's author, ADR-140), or takes it away (null). A position off the map is refused.</summary>
    public void SetGrail(MapPosition? position)
    {
        Unstarted("The Grail is buried");
        if (position is { } at && !_state.Map.Contains(at))
        {
            throw new ArgumentOutOfRangeException(nameof(position), $"{at} is not on the map.");
        }

        _state.Grail.Position = position;
    }

    /// <summary>
    /// The map events; refused when they do not fit the map (<see cref="MapEventRules"/>). The editor passes <paramref name="check"/> false: events
    /// being written may not fit yet, and its validator shows the problems.
    /// </summary>
    public void SetMapEvents(MapEventSet set, bool check = true)
    {
        ArgumentNullException.ThrowIfNull(set);
        Unstarted("The map events can only be changed");
        if (check && MapEventRules.Problems(_state, set) is [var first, ..])
        {
            throw new ArgumentException(first, nameof(set));
        }

        _state.MapEvents.Load(set, _state.Options.CampaignVariables);
    }

    /// <summary>The victory and defeat conditions, the hero limit, the week events and the rumours (<see cref="ScenarioRules"/>).</summary>
    public void SetRules(ScenarioRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        Unstarted("The rules can only be changed");
        if (rules.MaxHeroes is < 1 or > ScenarioRules.HeroLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(rules), rules.MaxHeroes, $"A player may have 1 to {ScenarioRules.HeroLimit} heroes.");
        }

        if (rules.Rumours.FirstOrDefault(r => !ScenarioRules.IsFitRumour(r)) is { } rumour)
        {
            throw new ArgumentException($"A rumour is one line of 1 to {ScenarioRules.RumourLength} characters: '{rumour}'.", nameof(rules));
        }

        if (rules.Rumours.Count > ScenarioRules.MaxRumours)
        {
            throw new ArgumentException($"A map has at most {ScenarioRules.MaxRumours} rumours.", nameof(rules));
        }

        _state.Rules = rules;
    }

    /// <summary>Refuses a setting once the game started: "<paramref name="what"/> before the game starts."</summary>
    private void Unstarted(string what)
    {
        if (_state.IsStarted)
        {
            throw new InvalidOperationException($"{what} before the game starts.");
        }
    }
}
