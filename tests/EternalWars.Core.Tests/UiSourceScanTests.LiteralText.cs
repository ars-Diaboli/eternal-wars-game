using System.Text.RegularExpressions;

namespace EternalWars.Core.Tests;

/// <summary>The UI's literal English (ADR-496, ADR-546): text a player reads that does not go through the text table, only in the listed files.</summary>
public sealed partial class UiSourceScanTests
{
    /// <summary>A control's text property given a literal: <c>Text = "…"</c>, <c>TooltipText = "…"</c> and the like.</summary>
    private static readonly Regex TextProperty = new(
        @"\b(?:Text|TooltipText|PlaceholderText|Title|DialogText|OkButtonText|CancelButtonText|Prefix|Suffix)\s*=\s*[$@]*$", RegexOptions.Compiled);

    /// <summary>A word: two letters or more.</summary>
    private static readonly Regex Word = new("[A-Za-z]{2,}", RegexOptions.Compiled);

    /// <summary>Two words with a space (and maybe a comma or a stop) between them: a phrase, wherever it is passed.</summary>
    private static readonly Regex Phrase = new(@"[A-Za-z]{2,}[,;:.!?]?\s+[A-Za-z]", RegexOptions.Compiled);

    /// <summary>A text-table key (<c>menu.new-game</c>), a pattern (<c>^…</c>), a path or an identifier with no space: not a sentence.</summary>
    private static readonly Regex NotProse = new(@"^(?:[a-z0-9_-]+(?:\.[a-z0-9_-]+)+|\^.*|res://.*|user://.*)$", RegexOptions.Compiled | RegexOptions.Singleline);

    /// <summary>The statement before a literal that says nobody reads it on a screen: a log line, an exception, an attribute, a pattern, a node's name, shader code.</summary>
    private static readonly Regex NotShown = new(
        @"\bGD\s*\.\s*(?:Print\w*|Push\w*)|\bthrow\b|Exception\s*\(|\bDebug\s*\.|\bTrace\s*\.|\bHandlerTimes\s*\.|\bRegex\b|\[\s*(?:assembly\s*:\s*)?"
        + @"(?:GeneratedRegex|Description|Obsolete|SuppressMessage)\b|\b(?:Name|Code)\s*=\s*[$@]*$",
        RegexOptions.Compiled);

    /// <summary>A statement's start in code: the text after it up to a literal is the literal's statement.</summary>
    private static readonly Regex StatementStart = new(@"[;{}]", RegexOptions.Compiled | RegexOptions.RightToLeft);

    /// <summary>The developers' own screens, whose text no player reads: the timing probes and their reports, the budget overlay, the style sample, the 2D harness.</summary>
    private static readonly Regex DevelopersOnly = new(
        @"(?:PerfProbe|PerfComposer|BudgetOverlay)\.cs$|^Godot/EternalWars\.Godot\.UI/Debugging/|^Apps/EternalWars\.Harness2D/", RegexOptions.Compiled);

    /// <summary>The UI files that hold literal English a player reads, with how many such texts each; a count only falls.</summary>
    private static readonly Dictionary<string, int> LiteralEnglishFiles = new(StringComparer.Ordinal)
    {
        ["Apps/EternalWars.Game/CampaignComposer.cs"] = 7,
        ["Apps/EternalWars.Game/NetworkComposer.cs"] = 14,
        ["Apps/EternalWars.Game/NewGameChoices.cs"] = 4,
        ["Apps/EternalWars.Game/PlayTestComposer.cs"] = 4,
        ["Apps/EternalWars.Game/ReplayComposer.cs"] = 3,
        ["Apps/EternalWars.Game/SaveComposer.cs"] = 22,
        ["Apps/EternalWars.Game/SessionComposer.cs"] = 4,
        ["Apps/EternalWars.Game/SettingsComposer.cs"] = 1,
        ["Apps/EternalWars.MapEditor/ContextMenuComposer.cs"] = 3,
        ["Apps/EternalWars.MapEditor/EditComposer.cs"] = 24,
        ["Apps/EternalWars.MapEditor/EditorParts.cs"] = 1,
        ["Apps/EternalWars.MapEditor/FileComposer.cs"] = 20,
        ["Apps/EternalWars.MapEditor/GenerateComposer.cs"] = 2,
        ["Apps/EternalWars.MapEditor/Main.cs"] = 5,
        ["Apps/EternalWars.MapEditor/MapComposer.cs"] = 8,
        ["Apps/EternalWars.MapEditor/MenuComposer.cs"] = 15,
        ["Apps/EternalWars.MapEditor/TestComposer.cs"] = 5,
        ["Apps/EternalWars.MapEditor/ViewComposer.cs"] = 24,
        ["Apps/EternalWars.MapEditor/WindowComposer.cs"] = 2,
        ["Godot/EternalWars.Godot.Shared/Map/GrailView.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Battle/AutoCombatPanel.cs"] = 13,
        ["Godot/EternalWars.Godot.UI/Battle/BattleHud.cs"] = 45,
        ["Godot/EternalWars.Godot.UI/Battle/BattleLossRow.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Battle/BattleSidePlate.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Battle/BattleStackPanel.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Battle/BattleTimeline.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Battle/CombatSettingsWindow.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Books/HeroSpellBook.cs"] = 11,
        ["Godot/EternalWars.Godot.UI/Books/SpellBookParts.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Books/SpellBookView.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/BansPanel.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/ConditionsPanel.cs"] = 26,
        ["Godot/EternalWars.Godot.UI/Editor/EventsPanel.Forms.cs"] = 33,
        ["Godot/EternalWars.Godot.UI/Editor/EventsPanel.cs"] = 39,
        ["Godot/EternalWars.Godot.UI/Editor/FairnessPanel.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Editor/GeneralSettingsPanel.cs"] = 15,
        ["Godot/EternalWars.Godot.UI/Editor/GeneratePanel.cs"] = 10,
        ["Godot/EternalWars.Godot.UI/Editor/Help/EditorHelp.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Editor/Help/HelpWindow.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Editor/HistoryPanel.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/ContentInspectors.cs"] = 22,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/HeroInspector.cs"] = 13,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/InspectorForm.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/MonsterInspector.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/OwnedObjectInspectors.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/PandorasBoxInspector.cs"] = 10,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/PicturePicker.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/SphinxInspector.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Editor/Inspector/TownInspector.cs"] = 12,
        ["Godot/EternalWars.Godot.UI/Editor/InspectorPanel.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Editor/LayersPanel.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Editor/MinimapPanel.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Editor/ObjectBrowser.cs"] = 16,
        ["Godot/EternalWars.Godot.UI/Editor/OverlaysPanel.cs"] = 17,
        ["Godot/EternalWars.Godot.UI/Editor/PlayTestWindow.cs"] = 14,
        ["Godot/EternalWars.Godot.UI/Editor/PlayersPanel.cs"] = 17,
        ["Godot/EternalWars.Godot.UI/Editor/ProblemsPanel.cs"] = 23,
        ["Godot/EternalWars.Godot.UI/Editor/RumoursPanel.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/CommandPalette.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/EditorWorkspace.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/EmptyStateCard.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/FileService.cs"] = 22,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/GoToBox.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/MapSettingsWindow.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/NameBox.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/NewMapWizard.cs"] = 24,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/PreferencesWindow.cs"] = 16,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/ResizeWindow.cs"] = 29,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/ShortcutEditor.cs"] = 12,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/StatusBarView.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/Shell/TemplateFileService.cs"] = 17,
        ["Godot/EternalWars.Godot.UI/Editor/Template/ConnectionInspector.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Editor/Template/TemplateGraphEdits.cs"] = 13,
        ["Godot/EternalWars.Godot.UI/Editor/Template/TemplateGraphTools.cs"] = 11,
        ["Godot/EternalWars.Godot.UI/Editor/Template/TemplateInspector.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Editor/Template/TemplateSeedsTab.cs"] = 34,
        ["Godot/EternalWars.Godot.UI/Editor/Template/TemplateSettingsInspector.cs"] = 23,
        ["Godot/EternalWars.Godot.UI/Editor/Template/TemplateTopRow.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Editor/Template/TemplateViews.cs"] = 13,
        ["Godot/EternalWars.Godot.UI/Editor/Template/ZoneInspector.cs"] = 30,
        ["Godot/EternalWars.Godot.UI/Editor/Template/ZonePresetMenus.cs"] = 12,
        ["Godot/EternalWars.Godot.UI/Editor/TemplateEditorPanel.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Editor/TemplateGraphView.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/TextsPanel.cs"] = 10,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/BrushTools.cs"] = 26,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/ClickTools.cs"] = 20,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/EditorTool.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/EditorToolContext.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/FragmentTools.cs"] = 11,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/MeasureTool.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/ScatterTool.cs"] = 18,
        ["Godot/EternalWars.Godot.UI/Editor/Tools/SelectTools.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Editor/WeekEventsPanel.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/HeroIcons.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/AdventureActionButtons.cs"] = 14,
        ["Godot/EternalWars.Godot.UI/Hud/AdventureHud.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Hud/AdventureInputController.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Hud/AdventureIntelPanel.cs"] = 19,
        ["Godot/EternalWars.Godot.UI/Hud/AdventureMinimap.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/AdventureScreenLayer.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Hud/ArmyStrip.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/CalendarLabel.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/CheatPanel.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Hud/DwellingPanel.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Hud/EndTurnQuestionPanel.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Hud/ExchangeScreen/ExchangeHeroPanel.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/ExchangeScreen/ExchangeScreenKeys.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Hud/ExchangeScreenPanel.cs"] = 24,
        ["Godot/EternalWars.Godot.UI/Hud/GameFlowStatus.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Hud/HeroHoverCard.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreen/HeroDismissSection.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreen/HeroGearSection.cs"] = 19,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreen/HeroHeaderSection.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreen/HeroScreenKeys.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreen/HeroSkillIconsSection.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreen/WarMachineSlotsSection.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Hud/HeroScreenPanel.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/KingdomOverviewPanel.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Hud/MarketplacePanel.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Hud/NoticePanel.cs"] = 33,
        ["Godot/EternalWars.Godot.UI/Hud/PuzzleMapPanel.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Hud/QuestLogPanel.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Hud/RankingTableView.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Hud/ReplayControlBar.cs"] = 19,
        ["Godot/EternalWars.Godot.UI/Hud/SelectedHeroCard.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Hud/ThievesGuildPanel.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Hud/TownPanel.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/BlacksmithSection.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/BuildingTreeSection.cs"] = 10,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/CaravanSection.cs"] = 15,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/DwellingsSection.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/GovernorSection.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TavernCard.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TavernSection.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownArmiesSection.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownHeaderSection.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownScreenKeys.cs"] = 13,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownScreenPanel.Defences.cs"] = 17,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownScreenPanel.Hall.cs"] = 18,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownScreenPanel.Recruitment.cs"] = 23,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownScreenPanel.Shops.cs"] = 35,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TownScreenPanel.cs"] = 35,
        ["Godot/EternalWars.Godot.UI/Hud/TownScreen/TransformerSection.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Hud/TurnPanel.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/ResourceIcons.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Setup/CampaignScreen.cs"] = 7,
        ["Godot/EternalWars.Godot.UI/Setup/ChatPanel.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Setup/GameOptionsForm.cs"] = 11,
        ["Godot/EternalWars.Godot.UI/Setup/LobbyScreen.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Setup/MapList.cs"] = 26,
        ["Godot/EternalWars.Godot.UI/Setup/MultiplayerScreen.cs"] = 11,
        ["Godot/EternalWars.Godot.UI/Setup/NewGameScreen.Generating.cs"] = 4,
        ["Godot/EternalWars.Godot.UI/Setup/NewGameScreen.Lan.cs"] = 24,
        ["Godot/EternalWars.Godot.UI/Setup/NewGameScreen.cs"] = 18,
        ["Godot/EternalWars.Godot.UI/Setup/PausePanel.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Setup/PlayerTable.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Setup/RandomMapForm.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Setup/RandomPlayerRow.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Setup/ReplayListScreen.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Setup/SavedGameScreen.cs"] = 13,
        ["Godot/EternalWars.Godot.UI/Setup/ScenarioForm.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Setup/SeatControllers.cs"] = 2,
        ["Godot/EternalWars.Godot.UI/Setup/SetupPickers.cs"] = 13,
        ["Godot/EternalWars.Godot.UI/Setup/TournamentLengthRow.cs"] = 6,
        ["Godot/EternalWars.Godot.UI/Widgets/ArmyActionStrip.cs"] = 25,
        ["Godot/EternalWars.Godot.UI/Widgets/ArmyBar.cs"] = 20,
        ["Godot/EternalWars.Godot.UI/Widgets/ArtifactTile.cs"] = 3,
        ["Godot/EternalWars.Godot.UI/Widgets/BackpackGrid.cs"] = 8,
        ["Godot/EternalWars.Godot.UI/Widgets/BuildingTile.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Widgets/ConfirmDialog.cs"] = 1,
        ["Godot/EternalWars.Godot.UI/Widgets/CreatureCard.cs"] = 5,
        ["Godot/EternalWars.Godot.UI/Widgets/HeroPortraitCard.cs"] = 11,
        ["Godot/EternalWars.Godot.UI/Widgets/SliderDialog.cs"] = 9,
    };

    /// <summary>
    /// What the scan counts, a file at a time in the Godot tiers: a string literal (plain, verbatim or interpolated, the holes left out) that is
    /// handed to a control's text property (<c>Text</c>, <c>TooltipText</c>, <c>PlaceholderText</c>, <c>Title</c>, a dialog's texts, a spin box's
    /// <c>Prefix</c> / <c>Suffix</c>) and holds a word, or that holds a phrase (two words with a space) wherever it is passed: a label's helper, a
    /// status line, a menu, a refusal. It leaves out keys, patterns and paths, and a literal whose statement is a log line, an exception, an
    /// attribute, a pattern, a node's name or shader code. What it cannot see: a single word handed to a helper (<c>Row("Team", …)</c>), English
    /// made in the core (<c>InfoSheets</c>, refusals, which ADR-496 moves on its own), and a phrase built from single words.
    /// </summary>
    [Fact]
    public void OnlyTheListedUiFiles_HoldLiteralEnglish_AndOnlyLess()
    {
        var found = SourceTree.Under(GodotTiers)
            .Where(f => !DevelopersOnly.IsMatch(f.Path))
            .Select(f => (f.Path, Lines: LiteralEnglish(f).ToList()))
            .Where(f => f.Lines.Count > 0)
            .ToDictionary(f => f.Path, f => f.Lines, StringComparer.Ordinal);

        var problems = new List<string>();
        foreach (var (path, lines) in found.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            var allowed = LiteralEnglishFiles.GetValueOrDefault(path);
            var where = $"lines {string.Join(", ", lines.Distinct())}";
            if (lines.Count > allowed)
            {
                problems.Add(
                    $"{path}: {lines.Count} literal English texts a player reads, {allowed} allowed ({where}). Put the new text in the English table "
                    + "(src/Core/data/text/en.csv) and show it with Texts.Key(\"…\") or Texts.Line(\"…\", …) (ADR-496, ADR-546).");
            }
            else if (lines.Count < allowed)
            {
                problems.Add($"{path}: {lines.Count} literal English texts, {allowed} listed. Lower its count in {nameof(UiSourceScanTests)}.{nameof(LiteralEnglishFiles)} to {lines.Count}.");
            }
        }

        problems.AddRange(LiteralEnglishFiles.Keys.Where(k => !found.ContainsKey(k)).Order(StringComparer.Ordinal)
            .Select(k => $"{k}: listed in {nameof(UiSourceScanTests)}.{nameof(LiteralEnglishFiles)}, but it holds no literal English now. Take it off the list."));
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
