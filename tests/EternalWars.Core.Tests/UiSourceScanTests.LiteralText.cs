using System.Text.RegularExpressions;

namespace EternalWars.Core.Tests;

/// <summary>Literal English (ADR-496, ADR-546, ADR-756): text a player reads that does not go through the text table, only in the listed files of the UI and the core.</summary>
public sealed partial class UiSourceScanTests
{
    /// <summary>A control's text property given a literal: <c>Text = "…"</c>, <c>TooltipText = "…"</c> and the like.</summary>
    private static readonly Regex TextProperty = new(
        @"\b(?:Text|TooltipText|PlaceholderText|Title|DialogText|OkButtonText|CancelButtonText|Prefix|Suffix|Format)\s*=\s*[$@]*$", RegexOptions.Compiled);

    /// <summary>A word: two letters or more.</summary>
    private static readonly Regex Word = new("[A-Za-z]{2,}", RegexOptions.Compiled);

    /// <summary>Two words with a space (and maybe a comma or a stop) between them: a phrase, wherever it is passed.</summary>
    private static readonly Regex Phrase = new(@"[A-Za-z]{2,}[,;:.!?]?\s+[A-Za-z]", RegexOptions.Compiled);

    /// <summary>A text-table key (<c>menu.new-game</c>), a pattern (<c>^…</c>), a path or an identifier with no space: not a sentence.</summary>
    private static readonly Regex NotProse = new(@"^(?:[a-z0-9_-]+(?:\.[a-z0-9_-]+)+|\^.*|res://.*|user://.*)$", RegexOptions.Compiled | RegexOptions.Singleline);

    /// <summary>
    /// The statement before a literal that says nobody reads it on a screen: a log line, an exception, an attribute, a pattern, a node's name,
    /// shader code, an object's part of the state digest.
    /// </summary>
    private static readonly Regex NotShown = new(
        @"\bGD\s*\.\s*(?:Print\w*|Push\w*)|\bthrow\b|Exception\s*\(|\bDebug\s*\.|\bTrace\s*\.|\bHandlerTimes\s*\.|\bRegex\b|\[\s*(?:assembly\s*:\s*)?"
        + @"(?:GeneratedRegex|Description|Obsolete|SuppressMessage)\b|\b(?:Name|Code)\s*=\s*[$@]*$|\bDigestState\s*\(",
        RegexOptions.Compiled);

    /// <summary>A statement's start in code: the text after it up to a literal is the literal's statement.</summary>
    private static readonly Regex StatementStart = new(@"[;{}]", RegexOptions.Compiled | RegexOptions.RightToLeft);

    /// <summary>The developers' own screens, whose text no player reads: the timing probes and their reports, the budget overlay, the style sample, the 2D harness.</summary>
    private static readonly Regex DevelopersOnly = new(
        @"(?:PerfProbe|PerfComposer|BudgetOverlay)\.cs$|^Godot/EternalWars\.Godot\.UI/Debugging/|^Apps/EternalWars\.Harness2D/", RegexOptions.Compiled);

    /// <summary>
    /// The UI files whose literals the scan takes for English a player reads and that no player reads, with how many each has: every text shown
    /// is in the English table. A count only falls; a new entry needs its reason here.
    /// </summary>
    private static readonly Dictionary<string, int> LiteralEnglishFiles = new(StringComparer.Ordinal)
    {
        ["Apps/EternalWars.Game/CampaignComposer.cs"] = 1, // the editor's folder of maps on the disk
        ["Apps/EternalWars.Game/NewGameChoices.cs"] = 2, // the editor's folders of maps and templates
        ["Apps/EternalWars.MapEditor/Main.cs"] = 1, // the timing report's line
        ["Godot/EternalWars.Godot.UI/Editor/Help/EditorHelp.cs"] = 3, // headings of the design documents the help pages are cut from
        ["Godot/EternalWars.Godot.UI/Widgets/ArmyBar.cs"] = 1, // the name the smoke scripts press the portrait by
    };

    /// <summary>
    /// The core's files whose words are not the screens' own: content written in code (the shipped maps and campaigns, the names of objects,
    /// skills and war machines, the words of a generated map's signs), what developers read (the timing, load and memory reports, the AI's log,
    /// the state digest) and the member names of the LAN views' contract.
    /// </summary>
    private static readonly Regex ContentOrReports = new(
        @"^Core/EternalWars\.Core\.(?:Domain/(?:Scenarios/(?:\w+(?:Scenarios?|Campaign(?:\.Prologue)?)|MapSketch|SampleMaps)|Objects/BuiltInMapObjects"
        + @"|Heroes/Skills|Battles/WarMachines)\.cs|Generation/SignPlacer\.cs"
        + @"|Domain/(?:Editing/EditorTimings|Game/(?:GameTimings|GameStateDigest|RenderLoad|ScenarioTracking|WorkCounters)|Towns/TownSceneBudget"
        + @"|Presentation/MemoryPolicy|AI/TargetValuer)\.cs|Network/View(?:Fields|Members)\.cs)",
        RegexOptions.Compiled);

    /// <summary>
    /// The core's other files whose literals the scan takes for English a player reads, with how many each has and what they are. A line a
    /// screen shows never joins them: a rule gives its key (<c>KeyedLine</c>), and what is made only to be shown writes it with <c>Texts.Line</c>.
    /// </summary>
    private static readonly Dictionary<string, int> CoreEnglishFiles = new(StringComparer.Ordinal)
    {
        // What a file's author got wrong, or which file was left out: told in the log, or to whoever writes the file.
        ["Core/EternalWars.Core.Data/Campaigns/CampaignSerializer.cs"] = 5,
        ["Core/EternalWars.Core.Data/Maps/MapConverter.cs"] = 1,
        ["Core/EternalWars.Core.Data/Maps/MapFileSummary.cs"] = 1,
        ["Core/EternalWars.Core.Data/Templates/TemplateFolder.cs"] = 2,
        ["Core/EternalWars.Core.Domain/Artifacts/ArtifactCatalog.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Creatures/CreatureDefinition.cs"] = 6,
        ["Core/EternalWars.Core.Domain/Heroes/HeroRoster.cs"] = 2,
        ["Core/EternalWars.Core.Domain/Magic/Parsing/SpellEffectHeads.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Magic/Parsing/SpellEffectReader.cs"] = 13,
        ["Core/EternalWars.Core.Domain/Objects/MapObjectDefinition.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Objects/SceneryVariants.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Presentation/SceneryArt.cs"] = 1,

        // Kept in the command log, in a save or in the state digest, which read the same in every language.
        ["Core/EternalWars.Core.Data/Records/SavedGameStart.cs"] = 1, // why a simultaneous day ended
        ["Core/EternalWars.Core.Domain/Decisions/PendingDecision.cs"] = 1, // a quest's question; DecisionText shows it in the language chosen
        ["Core/EternalWars.Core.Domain/MapEvents/MapEventRuns.cs"] = 2,
        ["Core/EternalWars.Core.Domain/MapEvents/MapEventService.cs"] = 1, // a quest's two answers, shown as its question is
        ["Core/EternalWars.Core.Domain/MapEvents/MapEventState.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Objects/PandorasBox.cs"] = 2,
        ["Core/EternalWars.Core.Domain/Objects/VisitLog.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Towns/Town.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Turns/SimultaneousDayWatch.cs"] = 4, // why a simultaneous day is played again

        // Written into a generated map, as its author's words would be.
        ["Core/EternalWars.Core.Generation/EditorMapGenerator.cs"] = 2,
        ["Core/EternalWars.Core.Generation/TreasurePlacer.cs"] = 2,

        // The start of a file's, a resource's or a key's name, and a date's pattern.
        ["Core/EternalWars.Core.Data/AutosaveFolder.cs"] = 1,
        ["Core/EternalWars.Core.Data/Maps/BuiltInMaps.cs"] = 1,
        ["Core/EternalWars.Core.Data/Records/SaveSlotText.cs"] = 1,
        ["Core/EternalWars.Core.Data/Stamps/BuiltInStamps.cs"] = 1,
        ["Core/EternalWars.Core.Data/Templates/BuiltInTemplates.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Localisation/EnumNames.cs"] = 1,

        // For developers: an exception's text, a launch argument's fault, a stage's time, a part of an undo step that has its own name, a debugger.
        ["Core/EternalWars.Core.Domain/Editing/EditorContext.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Game/PlayTest.cs"] = 4,
        ["Core/EternalWars.Core.Domain/Game/ScenarioSetup.cs"] = 11,
        ["Core/EternalWars.Core.Domain/Objects/CreatureBank.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Objects/MapObject.cs"] = 1,
        ["Core/EternalWars.Core.Domain/Objects/Orientation.cs"] = 1,
        ["Core/EternalWars.Core.Generation/MapGenerator.cs"] = 2,
        ["Core/EternalWars.Core.Network/NetMessages.cs"] = 1,
    };

    /// <summary>
    /// What the scan counts, a file at a time in the Godot tiers: a string literal (plain, verbatim or interpolated, the holes left out) that is
    /// handed to a control's text property (<c>Text</c>, <c>TooltipText</c>, <c>PlaceholderText</c>, <c>Title</c>, a dialog's texts, a spin box's
    /// <c>Format</c>) and holds a word, or that holds a phrase (two words with a space) wherever it is passed: a label's helper, a
    /// status line, a menu, a refusal. It leaves out keys, patterns and paths, and a literal whose statement is a log line, an exception, an
    /// attribute, a pattern, a node's name or shader code. What it cannot see: a single word handed to a helper (<c>Row("Team", …)</c>), and a
    /// phrase built from single words.
    /// </summary>
    [Fact]
    public void OnlyTheListedUiFiles_HoldLiteralEnglish_AndOnlyLess() =>
        OnlyListed(GodotTiers, DevelopersOnly, LiteralEnglishFiles, nameof(LiteralEnglishFiles));

    /// <summary>The same scan over the core (ADR-756), whose lines a screen shows: a refusal, a check's finding, an information sheet, a step's name.</summary>
    [Fact]
    public void OnlyTheListedCoreFiles_HoldLiteralEnglish_AndOnlyLess() =>
        OnlyListed(["Core"], ContentOrReports, CoreEnglishFiles, nameof(CoreEnglishFiles));

    private static void OnlyListed(string[] folders, Regex leftOut, Dictionary<string, int> listed, string list)
    {
        var found = SourceTree.Under(folders)
            .Where(f => !leftOut.IsMatch(f.Path))
            .Select(f => (f.Path, Lines: LiteralEnglish(f).ToList()))
            .Where(f => f.Lines.Count > 0)
            .ToDictionary(f => f.Path, f => f.Lines, StringComparer.Ordinal);

        var problems = new List<string>();
        foreach (var (path, lines) in found.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            var allowed = listed.GetValueOrDefault(path);
            var where = $"lines {string.Join(", ", lines.Distinct())}";
            if (lines.Count > allowed)
            {
                problems.Add(
                    $"{path}: {lines.Count} literal English texts a player reads, {allowed} allowed ({where}). Put the new text in the English table "
                    + "(src/Core/data/text/en.csv) and show it with Texts.Key(\"…\") or Texts.Line(\"…\", …) (ADR-496, ADR-546).");
            }
            else if (lines.Count < allowed)
            {
                problems.Add($"{path}: {lines.Count} literal English texts, {allowed} listed. Lower its count in {nameof(UiSourceScanTests)}.{list} to {lines.Count}.");
            }
        }

        problems.AddRange(listed.Keys.Where(k => !found.ContainsKey(k)).Order(StringComparer.Ordinal)
            .Select(k => $"{k}: listed in {nameof(UiSourceScanTests)}.{list}, but it holds no literal English now. Take it off the list."));
        Holds(problems);
    }

    /// <summary>The line of each literal of <paramref name="file"/> that a player reads.</summary>
    private static IEnumerable<int> LiteralEnglish(SourceFile file)
    {
        foreach (var literal in file.Literals)
        {
            var text = Regex.Replace(literal.Text.Replace("{}", " ", StringComparison.Ordinal), @"\\[nrt]", " ");
            if (NotProse.IsMatch(literal.Text) || !Word.IsMatch(text))
            {
                continue;
            }

            var start = StatementStart.Match(file.Code, 0, literal.Start) is { Success: true } boundary ? boundary.Index + 1 : 0;
            var statement = file.Code[start..literal.Start];
            if (!NotShown.IsMatch(statement) && (TextProperty.IsMatch(statement) || Phrase.IsMatch(text)))
            {
                yield return file.LineOf(literal.Start);
            }
        }
    }
}
