using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Generation;

/// <summary>
/// A map generated for the editor: the scenario to open in a new <see cref="MapEditorSession"/>, how it was generated, and what to show the designer
/// (the generator's problems if every attempt had some, and the map validator's findings).
/// </summary>
public sealed record EditorMap(GameState Scenario, GenerationResult Generation, IReadOnlyList<MapIssue> Issues)
{
    public IReadOnlyList<string> Problems => Generation.Problems;
}

/// <summary>
/// The editor's "Generate from template" (ADR-064, RMG-7): generates a map and assembles it like the new-game screen would, as an ordinary,
/// editable scenario. Like "New" it starts a new map (and a new undo history) rather than being an edit of the open one.
/// <list type="bullet">
/// <item>Players: one per start slot, the first <c>players</c> slots (default: all); the other slots keep their towns, neutral. Players are named by
/// colour (<see cref="PlayerNames"/>); a player-start slot is human up to the template's <see cref="MapTemplate.MaxHumans"/>, an AI-only slot is a
/// computer player. Teams come from the start zones.</item>
/// <item>Towns: the designer's pick per slot (<c>towns</c>, slot → town type), else drawn from the seed; either way the start zone is painted native.
/// A town changed in the editor afterwards keeps the terrain it was generated with.</item>
/// <item>Start towns, start heroes and their armies, garrisons and rules are the game's (<see cref="ScenarioAssembler"/>), so the generated map is
/// playable as it is; the designer can change any of it.</item>
/// <item>The map's description records the template, size, seed, attempt and generator version, so it can be generated again.</item>
/// </list>
/// </summary>
public static class EditorMapGenerator
{
    /// <summary>Player names by slot, in the order of the editor's player colours.</summary>
    public static IReadOnlyList<string> PlayerNames => Domain.Players.Player.ColourNames;

    /// <summary>
    /// The players the editor generates for: <paramref name="players"/> start slots from slot 0 (null = every slot of the template).
    /// <paramref name="humans"/> (the new-map wizard's kinds, ADR-259) makes a slot's player a computer one with false (a slot it does not
    /// reach keeps its default); a person's slot is still a player start within the template's human limit.
    /// </summary>
    public static IReadOnlyList<PlayerSetup> Players(
        MapTemplate template, int? players = null, IReadOnlyDictionary<int, string>? towns = null, IReadOnlyList<bool>? humans = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        var count = players ?? template.MaxPlayers;
        if (count < 1 || count > template.MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(nameof(players), count, $"{template.Name} has {template.MaxPlayers} start slots.");
        }

        foreach (var slot in towns?.Keys.Where(s => s < 0 || s >= count) ?? [])
        {
            throw new ArgumentException($"Start slot {slot} has no player.", nameof(towns));
        }

        var people = template.MaxHumans ?? int.MaxValue;
        var setups = new List<PlayerSetup>();
        for (var slot = 0; slot < count; slot++)
        {
            var zone = template.Zones.FirstOrDefault(z => z.Owner == slot && z.Type is ZoneType.PlayerStart or ZoneType.AiStart);
            var human = zone?.Type == ZoneType.PlayerStart && (humans is null || slot >= humans.Count || humans[slot]) && people-- > 0;
            setups.Add(new PlayerSetup(slot, slot < PlayerNames.Count ? PlayerNames[slot] : $"Player {slot + 1}", human,
                towns?.GetValueOrDefault(slot) ?? PlayerSetup.RandomTown));
        }

        return setups;
    }

    /// <summary>
    /// Generates the map. Refuses (with <see cref="ArgumentException"/>) a template with errors, a size the template does not support, and the
    /// player and town choices <see cref="Players"/> or <see cref="ScenarioAssembler"/> refuse. <paramref name="maxHeroes"/> overrides the template's
    /// hero limit (ADR-068). <paramref name="content"/> is the content tables to generate from (the built-in tables when left out); <paramref name="humans"/>
    /// are the players' kinds (<see cref="Players"/>).
    /// </summary>
    public static EditorMap Generate(
        MapTemplate template,
        int size,
        ulong seed,
        int? players = null,
        IReadOnlyDictionary<int, string>? towns = null,
        ContentCatalogs? content = null,
        int? maxHeroes = null,
        IReadOnlyList<bool>? humans = null,
        MapMonsterStrength monsters = MapMonsterStrength.Normal) =>
        Scenario(template, size, seed, players, towns, content, maxHeroes, humans, monsters, CancellationToken.None);

    internal static EditorMap Scenario(MapTemplate template, int size, ulong seed, int? players, IReadOnlyDictionary<int, string>? towns,
        ContentCatalogs? content, int? maxHeroes, IReadOnlyList<bool>? humans, MapMonsterStrength monsters, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(template);
        content ??= ContentCatalogs.Default;
        if (TemplateValidator.Validate(template, content).FirstOrDefault(i => i.Severity == IssueSeverity.Error) is { } error)
        {
            throw new ArgumentException($"The template has errors: {error.Message}", nameof(template));
        }

        if (!template.Sizes.Contains(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, $"{template.Name} supports the sizes {string.Join(", ", template.Sizes)}.");
        }

        var (scenario, generation) = MapGenerator.BuildScenario(template, size, seed, Players(template, players, towns, humans), new GameOptions(Seed: seed), content, maxHeroes, monsters, cancel);
        scenario.Map.Description = Describe(template, size, seed, generation);
        return new EditorMap(scenario, generation, MapValidator.Validate(scenario));
    }

    /// <summary>The description a generated map starts with.</summary>
    public static string Describe(MapTemplate template, int size, ulong seed, GenerationResult generation) =>
        $"Generated from the template \"{template.Name}\" at {size}×{size}, seed {seed}" +
        (generation.Attempt == 0 ? "" : $" (attempt {generation.Attempt})") +
        (generation.Map.Monsters == MapMonsterStrength.Normal ? "" : $", {generation.Map.Monsters.ToString().ToLowerInvariant()} monsters") +
        $", generator version {MapGenerator.Version}." +
        (template.Description.Length == 0 ? "" : $" {template.Description}");
}
