using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Generation;
using EternalWars.Godot.Shared;
using EternalWars.Godot.UI.Setup;
using Godot;

namespace EternalWars.Game;

/// <summary>What the new-game screen offers (composition): the hand-made scenarios and the random-map templates, from the game and the editor's folders.</summary>
internal static class NewGameChoices
{
    private const string EditorMapsFolder = "Eternal Wars Map Editor/maps";

    /// <summary>Where the editor's template editor saves (its <c>user://templates</c>, ADR-070).</summary>
    private const string EditorTemplatesFolder = "Eternal Wars Map Editor/templates";

    // Only the immutable built-ins and launch map are prepared off-thread. The editor folder is
    // enumerated at open, and file previews still invalidate on write.
    private static Task? _preparing;

    public static void Prepare()
    {
        if (_preparing is not null)
        {
            return;
        }

        var path = LaunchArguments.MapPath;
        var content = GameContent.All;
        _preparing = Task.Run(() =>
        {
            var first = InitialChoices(path, content)[0];
            try
            {
                first.PreviewMap();
            }
            catch (Exception e) when (e is FormatException or NotSupportedException or IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                // The normal selection path explains an unreadable launch map.
            }
        });
    }

    /// <summary>
    /// The map given with --map, the shipped maps (the demo, Two Towns, Ember March, the shipped map files, the three arenas), and every map saved
    /// by the editor, each with the new-game screen's tab it is listed on (ADR-201): those written in code by hand, a file by <see cref="MapKinds.Of"/>.
    /// </summary>
    public static List<ScenarioChoice> Scenarios()
    {
        _preparing?.GetAwaiter().GetResult();
        var choices = InitialChoices(LaunchArguments.MapPath, GameContent.All);
        var editorMaps = Path.Combine(Path.GetDirectoryName(OS.GetUserDataDir())!, EditorMapsFolder);
        if (Directory.Exists(editorMaps))
        {
            choices.AddRange(Directory.GetFiles(editorMaps, "*" + MapSerializer.FileExtension).Order().Select(file => FromFile(file, GameContent.All)));
        }

        return choices;
    }

    private static ScenarioChoice FromFile(string file, ContentCatalogs content)
    {
        var (kind, width, height) = Describe(file, content);
        GameState Create(GameOptions options) => MapConverter.ToGameState(MapSerializer.Load(file), content, options);
        return new(Path.GetFileName(file), Create, kind, width, height, () => Previews.Of(file, () => Create(GameOptions.Default)));
    }

    private static List<ScenarioChoice> InitialChoices(string? path, ContentCatalogs content)
    {
        var choices = new List<ScenarioChoice>();
        if (path is not null)
        {
            choices.Add(FromFile(path, content));
        }

        choices.Add(Built(Texts.Line("game.new-game-choices.demo-valley"), content => DemoScenario.Create(content: content), MapKind.Scenario));
        choices.Add(Built(Texts.Line("game.new-game-choices.two-towns"), TownsScenario.Create, MapKind.Scenario));
        choices.Add(Built(EmberMarchScenario.Name, EmberMarchScenario.Create, MapKind.Scenario));
        choices.AddRange(BuiltInMaps.All.Select(Shipped));
        choices.AddRange(ArenaScenarios.All.Select(arena => Built(arena.Name, content => arena.Create(content), MapKind.Arena)));
        return choices;

        // A built-in scenario goes through the map format like a file, so it starts the way a saved copy of it would. Its size is read once a run,
        // for sorting and filtering the list (ADR-204), and its preview once it is first chosen (P27).
        ScenarioChoice Built(string name, Func<ContentCatalogs, GameState> create, MapKind kind)
        {
            var (width, height) = BuiltSizes.TryGetValue(name, out var size) ? size : BuiltSizes[name] = SizeOf(create(content).Map);
            GameState Create(GameOptions options) =>
                MapConverter.ToGameState(MapConverter.ToDocument(create(content)), content, options);
            return new(name, Create, kind, width, height, () => Previews.Of(BuiltInKey + name, () => Create(GameOptions.Default)));
        }

        ScenarioChoice Shipped(BuiltInMap map)
        {
            GameState Create(GameOptions options) => map.Create(content, options);
            return new(
                map.Name, Create, map.Summary.Kind, map.Summary.Width, map.Summary.Height,
                () => Previews.Of(BuiltInKey + map.Name, () => Create(GameOptions.Default)));
        }

        static (int, int) SizeOf(EternalWars.Core.Domain.Map.AdventureMap map) => (map.Width, map.Height);
    }

    /// <summary>The built-in scenarios' sizes, worked out once a run: the content they are built from does not change while the game runs.</summary>
    private static readonly Dictionary<string, (int Width, int Height)> BuiltSizes = [];

    /// <summary>The previews' key of a built-in scenario: no file path starts with it.</summary>
    private const string BuiltInKey = "built-in:";

    /// <summary>
    /// The previews of the maps chosen on the new-game screen (P27), kept for the run so choosing a map again does not build its game again: a
    /// map file's by its path, until the file is written again; a built-in scenario's by its name.
    /// </summary>
    private static class Previews
    {
        private static readonly Dictionary<string, (DateTime Written, MapPreview Preview)> Kept = [];

        public static MapPreview Of(string key, Func<GameState> build)
        {
            var written = key.StartsWith(BuiltInKey, StringComparison.Ordinal) ? DateTime.MinValue : File.GetLastWriteTimeUtc(key);
            if (Kept.TryGetValue(key, out var kept) && kept.Written == written)
            {
                return kept.Preview;
            }

            var preview = MapPreview.Of(build());
            Kept[key] = (written, preview);
            return preview;
        }
    }

    /// <summary>
    /// The tab and size of a map file, read from its top-level fields without loading the map (P27); one that does not read is listed with the
    /// scenarios, of unknown size, where choosing it says why.
    /// </summary>
    private static (MapKind Kind, int Width, int Height) Describe(string file, ContentCatalogs content)
    {
        try
        {
            var summary = MapFileSummary.Read(file, content);
            return (summary.Kind, summary.Width, summary.Height);
        }
        catch (Exception e) when (e is FormatException or NotSupportedException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return (MapKind.Scenario, 0, 0);
        }
    }

    /// <summary>
    /// The shipped templates (ADR-086), then the valid ones the editor's template editor saved (ADR-117): generated on "Start" for
    /// the players set up, the map seed being the game seed. Each map generated is handed to <paramref name="generated"/> with how it was made.
    /// A choice's factory runs on the new-game screen's task (ADR-540): it reads only the template and the content tables, both unchanging.
    /// </summary>
    public static List<RandomMapChoice> RandomMaps(Action<GameState, GenerationInfo> generated) =>
    [
        .. BuiltInTemplates.All.Select(template => RandomMap(template, template.Name, generated)),
        .. TemplateFolder.LoadValid(Path.Combine(Path.GetDirectoryName(OS.GetUserDataDir())!, EditorTemplatesFolder), GD.PushWarning)
            .Select(u => RandomMap(u.Template, $"{u.Template.Name} ({Path.GetFileName(u.Path)})", generated)),
    ];

    private static RandomMapChoice RandomMap(MapTemplate template, string label, Action<GameState, GenerationInfo> generated)
    {
        var content = GameContent.All; // made here, on the main thread: the factory runs on a task
        return new(
            label,
            template.Description,
            template.Sizes,
            template.MinPlayers,
            template.TeamsLocked,
            StartSlots.Of(template).Select(s => new RandomMapSlot(s.Name, s.HumanAllowed, s.HumanByDefault, s.Team, s.PicksTier1Dwelling)).ToList(),
            request =>
            {
                var slots = StartSlots.Of(template);
                var players = request.Players
                    .Select(p => new PlayerSetup(p.Slot, slots[p.Slot].Name, p.IsHuman, p.Town ?? PlayerSetup.RandomTown, p.Hero is { } hero ? new HeroTypeId(hero) : (HeroTypeId?)null, p.Team, p.Tier1Dwelling))
                    .ToList();
                var (state, generation) = MapGenerator.Build(
                    template, request.Size, request.Options.Seed, players, request.Options, content, request.MaxHeroes, request.Monsters);
                generated(state, GenerationInfo.Of(template.Name, request.Size, request.Options.Seed, generation.Attempt, request.Monsters));
                return new RandomMapResult(state, generation.Problems) { Advisories = generation.Advisories };
            },
            template.MinTeams,
            template.MaxTeams,
            template.MaxHeroes,
            template.Tournament) { Fairness = template.Fairness.Describe() };
    }
}
