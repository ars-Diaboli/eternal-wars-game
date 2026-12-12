using EternalWars.Core.Domain.Game;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// A map the player can start: a name, a factory building its initial state for the chosen options, the tab it is listed on (ADR-201;
/// <see cref="MapKinds.Of"/> for a map file) and its size, for sorting and filtering the list (ADR-204; 0 when unknown: a file that does not load).
/// <see cref="Preview"/> is what the screen shows of the map when it is chosen (kept between choices, P27); without it, the map is built to
/// show it.
/// </summary>
public sealed record ScenarioChoice(
    string Name, Func<GameOptions, GameState> Create, MapKind Kind = MapKind.Scenario, int Width = 0, int Height = 0, Func<MapPreview>? Preview = null)
{
    /// <summary>The map's preview; throws as <see cref="Create"/> does for a map that does not load.</summary>
    public MapPreview PreviewMap() => Preview is { } preview ? preview() : MapPreview.Of(Create(GameOptions.Default));
}

/// <summary>
/// A start slot of a random map template: its player's name, whether a human may (and by default does) take it, its default team and whether its
/// player picks the start town's tier-1 dwelling (the start zone gives none).
/// </summary>
public sealed record RandomMapSlot(string Name, bool HumanAllowed, bool HumanByDefault, int Team, bool PicksTier1Dwelling = true);

/// <summary>
/// One player of a random map as set up: the slot, human or computer, the town (null = random) and hero (null = random), the team (null = the
/// template's, when locked) and the start town's tier-1 dwelling (a base creature id; null = random).
/// </summary>
public sealed record RandomMapPlayer(int Slot, bool IsHuman, string? Town, string? Hero, int? Team, Core.Domain.Common.CreatureId? Tier1Dwelling = null);

/// <summary>
/// What the screen asks the generator for: the map size, the players (the first slots, in order), the game options (their seed is the map's),
/// the hero limit (null = the template's, ADR-068) and the map's monster strength (RMG-17, ADR-420).
/// </summary>
public sealed record RandomMapRequest(
    int Size, IReadOnlyList<RandomMapPlayer> Players, GameOptions Options, int? MaxHeroes = null,
    Core.Generation.MapMonsterStrength Monsters = Core.Generation.MapMonsterStrength.Normal);

/// <summary>
/// A generated game and the generator's problems when every attempt had some (the player may still play it), and the gaps the template's
/// fairness rules make advisory (ADR-550), which never stop the game.
/// </summary>
public sealed record RandomMapResult(GameState State, IReadOnlyList<string> Problems)
{
    public IReadOnlyList<string> Advisories { get; init; } = [];
}

/// <summary>
/// A random map template the player can start (ADR-086): its sizes, the player count range, the start slots, a factory that generates the game
/// and its hero limit, and whether it makes a tournament (ADR-366). Refused setups (too many humans, a hero picked twice, ...) throw
/// <see cref="ArgumentException"/>, which the screen shows. The factory runs on a task (ADR-540): it may read only what does not change.
/// </summary>
public sealed record RandomMapChoice(
    string Name,
    string Description,
    IReadOnlyList<int> Sizes,
    int MinPlayers,
    bool TeamsLocked,
    IReadOnlyList<RandomMapSlot> Slots,
    Func<RandomMapRequest, RandomMapResult> Create,
    int? MinTeams = null,
    int? MaxTeams = null,
    int MaxHeroes = ScenarioRules.HeroLimit,
    bool Tournament = false)
{
    /// <summary>The template's fairness measures that are not enforced, as a sentence (ADR-550); empty when every one is.</summary>
    public string Fairness { get; init; } = "";
}
