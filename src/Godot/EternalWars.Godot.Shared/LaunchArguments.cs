using EternalWars.Core.Domain.Game;
using Godot;

namespace EternalWars.Godot.Shared;

/// <summary>App arguments after <c>--</c> and the engine's frame limit for scripted runs.</summary>
public static class LaunchArguments
{
    /// <summary>Godot consumes --quit-after before OS.GetCmdlineArgs. Ignore app arguments after the separator.</summary>
    internal static ulong? FrameLimit()
    {
        var args = System.Environment.GetCommandLineArgs().TakeWhile(arg => arg != "--").ToArray();
        var limit = Array.IndexOf(args, "--quit-after");
        return limit >= 0 && limit + 1 < args.Length && ulong.TryParse(args[limit + 1], out var frames) && frames > 0
            ? frames : null;
    }

    public static string? MapPath => Value("--map=");

    /// <summary>A settings file to use instead of the one in the user data folder (smoke tests start from the defaults).</summary>
    public static string? SettingsPath => Value("--settings=");

    /// <summary>A folder for the game's saves and autosaves instead of the one in the user data folder (smoke tests run side by side and leave the player's saves alone).</summary>
    public static string? SavesPath => Value("--saves=");

    /// <summary>A built-in scenario by name when no map is given (2D harness: <c>towns</c> for <c>TownsScenario</c>).</summary>
    public static string? Scenario => Value("--scenario=");

    /// <summary>A creature table to use instead of the shipped one (<see cref="GameContent.Creatures"/>).</summary>
    public static string? CreaturesPath => Value("--creatures=");

    /// <summary>A hero roster to use instead of the shipped one (<see cref="GameContent.Heroes"/>).</summary>
    public static string? HeroesPath => Value("--heroes=");

    /// <summary>A building table to use instead of the shipped one (<see cref="GameContent.Buildings"/>).</summary>
    public static string? BuildingsPath => Value("--buildings=");

    /// <summary>An artifact table to use instead of the shipped one (<see cref="GameContent.Artifacts"/>).</summary>
    public static string? ArtifactsPath => Value("--artifacts=");

    /// <summary>An artifact set table to use instead of the shipped one (<see cref="GameContent.Artifacts"/>).</summary>
    public static string? ArtifactSetsPath => Value("--artifact-sets=");

    /// <summary><c>--new-game</c>: the game opens on the new-game screen instead of the main menu (the smoke scripts, a map tried from the editor).</summary>
    public static bool NewGame => OS.GetCmdlineUserArgs().Contains("--new-game");

    /// <summary><c>--replay=&lt;file&gt;</c>: the game opens the replay viewer on this replay or save (the smoke scripts, ADR-164).</summary>
    public static string? ReplayPath => Value("--replay=");

    /// <summary>
    /// <c>--host</c> or <c>--host=&lt;port&gt;</c>: the game opens on the host's LAN lobby (ADR-194) instead of the main menu.
    /// </summary>
    public static bool Host => OS.GetCmdlineUserArgs().Any(a => a == "--host" || a.StartsWith("--host=", StringComparison.Ordinal));

    /// <summary>The port of <c>--host=&lt;port&gt;</c>; null for the default one.</summary>
    public static int? HostPort => int.TryParse(Value("--host="), out var port) ? port : null;

    /// <summary><c>--join=&lt;address&gt;[:&lt;port&gt;]</c>: the game joins the LAN lobby or game hosted there (ADR-194) instead of opening the main menu.</summary>
    public static string? Join => Value("--join=");

    /// <summary><c>--name=&lt;name&gt;</c>: the player's name in LAN games (the Multiplayer screen starts with it); the computer's user name when not given.</summary>
    public static string? PlayerName => Value("--name=");

    /// <summary>
    /// <c>--seed=&lt;number&gt;</c>: the new-game screen's games use this seed instead of a new one each, so a smoke scenario plays the same battles every
    /// run (ADR-235); null when not given or not a number.
    /// </summary>
    public static ulong? Seed => ulong.TryParse(Value("--seed="), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var seed) ? seed : null;

    /// <summary>
    /// A play-test from the map editor (EDIT-5, ADR-267): <c>--player=N</c> with <c>--others=ai|off</c>, <c>--reveal</c>,
    /// <c>--start=x,y,level</c>, <c>--day=N</c>, <c>--cheats</c>; both null when there is no <c>--player=</c>, the reason when one cannot be read.
    /// </summary>
    public static (PlayTestArguments? Arguments, string? Error) PlayTest => PlayTestArguments.Parse(OS.GetCmdlineUserArgs());

    /// <summary>
    /// <c>--perf=&lt;report&gt;</c>: the map editor times opening the <c>--map=</c> file, painting and validating (ADR-278, <c>tools/perf-editor.ps1</c>);
    /// the game times starting it hot-seat, its frames and its turn switches (ADR-472, <c>tools/perf-game.ps1</c>). Either writes the report there
    /// and quits.
    /// </summary>
    public static string? PerfReport => Value("--perf=");

    public static string? PerfBattle => Value("--perf-battle=");
    public static string PerfBattleExit => Value("--perf-battle-exit=")?.ToLowerInvariant() ?? "return";

    /// <summary>Reproduce the fixed 16 m pose and tilt curve used for geometry comparisons.</summary>
    internal static bool GeometryReferenceCamera { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-reference-camera");

    /// <summary>Compare the same game camera with every scenery copy submitted.</summary>
    internal static bool FullSceneryBatches { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-full-batches");

    /// <summary>Keep camera culling but use the visible tree mesh for every shadow.</summary>
    internal static bool FullTreeShadows { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-full-tree-shadows");

    internal static bool FullObjectShadows { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-full-object-shadows");

    internal static bool UnsplitTreeShadows { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-unsplit-tree-shadows");

    internal static bool FullLeafShadows { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-full-leaf-shadows");

    internal static bool FixedTreeBatches { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-fixed-tree-batches");
    internal static bool WideTreeBounds { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-wide-tree-bounds");

    internal static bool FullShadowMaterials { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-full-shadow-materials");
    internal static bool ProceduralClouds { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-procedural-clouds");
    internal static bool FullShadowReach { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-full-shadow-reach");
    internal static bool StaticShadows { get; } = OS.GetCmdlineUserArgs().Contains("--static-shadows");
    internal static bool CachedShadows { get; } = !OS.GetCmdlineUserArgs().Contains("--native-shadows")
        && (StaticShadows || OS.GetCmdlineUserArgs().Contains("--cached-shadows"));

    // Independent controls for matched adventure rendering checks (ADR-719).
    internal static bool NoContactShadows { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--no-contact-shadows");
    internal static bool FullMistGrid { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--full-mist-grid");
    internal static bool NoMapOcclusion { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-no-map-occlusion");
    internal static bool NativeSsao { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--native-ssao");
    internal static bool NoLightHistory { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--no-light-history");
    internal static bool ShowLightHistory { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--show-light-history");

    // Independent controls for the map image comparisons (ADR-723).
    internal static bool LegacyLeafMips { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--legacy-leaf-mips");
    internal static bool LegacySpecular { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--legacy-specular");
    internal static bool LegacyGtao { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--legacy-gtao");
    internal static bool LegacyTreeSubmission { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--legacy-tree-submission");
    internal static bool LegacyTreeWind { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--legacy-tree-wind");
    internal static bool LegacyEdgeFog { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--legacy-edge-fog");
    internal static bool NoTerrainBlend { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--no-terrain-blend");
    internal static bool NoMapBounce { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--no-map-bounce");
    internal static bool FixedParticles { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--fixed-particles");
    internal static bool NoMapTaa { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--no-map-taa");

    /// <summary>Use the importer's original scenery levels for matched geometry measurements (ADR-651).</summary>
    internal static bool ImportedSceneryLods { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-imported-lods");
    internal static bool PilotSceneryLods { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-pilot-lods");

    internal static bool FullCover { get; } = OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--geometry-full-cover");

    // The comparison supplies the same mesh list for original and authored levels.
    internal static int? GeometryTiles { get; } = OS.IsDebugBuild() ? Value("--geometry-tiles=") switch
    {
        "16" => 16,
        "8" => 8,
        _ => null,
    } : null;

    internal static string[] GeometryMeshes { get; } = GeometryTiles.HasValue
        ? Value("--geometry-meshes=")?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [] : [];

    /// <summary>
    /// <c>--perf-switches=N</c>: how many turns the game's timing hands over (8 without it; 16 times a second round of eight people, whose towns'
    /// layouts a kept layout spares, ADR-558).
    /// </summary>
    public static int? PerfSwitches => int.TryParse(Value("--perf-switches="), out var switches) && switches > 0 ? switches : null;

    public static int? PerfZoom { get; } = int.TryParse(Value("--perf-zoom="), out var zoom) && zoom is 7 or 15 or 28 ? zoom : null;

    public static bool PerfReveal { get; } = OS.GetCmdlineUserArgs().Contains("--perf-reveal");

    public static bool PerfEditorRx7900Xt => OS.GetCmdlineUserArgs().Contains("--perf-editor-rx7900xt");
    public static bool PerfEditorLodRollout => OS.GetCmdlineUserArgs().Contains("--perf-editor-lod-rollout");

    public static GamePerfProfile PerfProfile =>
        Enum.TryParse<GamePerfProfile>(Value("--perf-profile="), ignoreCase: true, out var profile) && Enum.IsDefined(profile)
            ? profile : GamePerfProfile.Standard;

    public static int PerfSeconds { get; } = int.TryParse(Value("--perf-seconds="), out var seconds) ? Math.Clamp(seconds, 0, 120) : 0;

    public static int PerfRestarts { get; } = int.TryParse(Value("--perf-restarts="), out var restarts) ? Math.Clamp(restarts, 1, 10) : 1;

    /// <summary><c>--fonts=b</c>: the UI in the second font pairing the plan proposes (ADR-294), for the owner's choice; the first otherwise.</summary>
    public static string? Fonts => Value("--fonts=");

    /// <summary>
    /// <c>--light-day=7</c>: the adventure map is lit as on that day of the week whatever the game's day (ADR-489), for the smoke runs' look of
    /// dawn and dusk; looks only.
    /// </summary>
    public static int? LightDay => int.TryParse(Value("--light-day="), out var day) && day is >= 1 and <= 7 ? day : null;

    /// <summary><c>--no-warmup</c>: no shader warm-up when a game begins (ADR-494), to measure what it saves.</summary>
    public static bool NoWarmup => OS.GetCmdlineUserArgs().Contains("--no-warmup");

    /// <summary><c>--pipelines</c>: logs the render pipelines compiled while frames are drawn, and the warm-up's (ADR-494).</summary>
    public static bool Pipelines => OS.GetCmdlineUserArgs().Contains("--pipelines");

    /// <summary><c>--language=de</c>: the screens' language for this run, over the setting (ADR-496); <c>pseudo</c> shows which lines are keyed.</summary>
    public static string? Language => Value("--language=");

    /// <summary><c>--texts=&lt;folder&gt;</c>: a designer's text tables, a <c>&lt;language&gt;.csv</c> each, put over the built-in ones (ADR-496).</summary>
    public static string? TextsPath => Value("--texts=");

    /// <summary>
    /// <c>--budget</c> or <c>--budget=&lt;width&gt;x&lt;height&gt;</c>: the game starts with the rendering budget overlay shown and writes its numbers
    /// to the log (ADR-308); with a size, the 3D scenes are rendered at that size whatever the window's (<see cref="BudgetSize"/>).
    /// </summary>
    public static bool Budget => OS.GetCmdlineUserArgs().Any(a => a == "--budget" || a.StartsWith("--budget=", StringComparison.Ordinal));

    /// <summary>The width and height of <c>--budget=2560x1440</c>; null without one or when it cannot be read.</summary>
    public static (int Width, int Height)? BudgetSize =>
        Value("--budget=")?.Split('x') is [var w, var h] && int.TryParse(w, out var width) && int.TryParse(h, out var height) && width > 0 && height > 0
            ? (width, height)
            : null;

    /// <summary>
    /// <c>--ui-sample</c> or <c>--ui-sample=&lt;fill&gt;</c>: the game shows the procedural panel style on trial alone (<c>UiStyleSample</c>) instead
    /// of the main menu; the fill is <c>black</c> (uniform black) or <c>clear</c> (uniform black, 60 % transparent), the dark gradient otherwise.
    /// </summary>
    public static bool UiSample => OS.GetCmdlineUserArgs().Any(a => a == "--ui-sample" || a.StartsWith("--ui-sample=", StringComparison.Ordinal));

    /// <summary>The fill of <c>--ui-sample=&lt;fill&gt;</c>; null without one.</summary>
    public static string? UiSampleFill => Value("--ui-sample=");

    /// <summary>Scripted input for smoke tests (<see cref="Controls.AutoInput"/>).</summary>
    public static string? AutoInput => Value("--autoinput=");

    /// <summary>
    /// <c>--show-cursor</c>: the game draws its cursor as a picture over everything, so Movie Maker's frames, which hold no system cursor, show it
    /// with its badge (a smoke run's check, ADR-553).
    /// </summary>
    public static bool ShowCursor => OS.GetCmdlineUserArgs().Contains("--show-cursor");

    private static string? Value(string prefix) =>
        OS.GetCmdlineUserArgs()
            .Where(a => a.StartsWith(prefix, StringComparison.Ordinal))
            .Select(a => a[prefix.Length..])
            .FirstOrDefault();
}
