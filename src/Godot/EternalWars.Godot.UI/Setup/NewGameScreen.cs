using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// New-game setup (ADR-201: five tabs, Scenarios, Random maps, Arenas, Tournaments and Campaign, each a list of its maps on the left, sorted and filtered by
/// size as the player chose (ADR-204), and the chosen one's details and players on the right, the game options under them (ADR-225): fog of war
/// (Permanent reveal or Refog) with the hero limit beside it, the difficulty as five chess-piece buttons, the turn timer as a checkbox with its
/// minutes, and the seed in debug builds only (a release build draws one for every game). Each player has a colour (a swatch: picking another
/// player's colour swaps the two). For a map: its players, with teams unless the map locks them (ADR-032), the town as a crest where the map
/// leaves it open; on an arena map a line on the mode and, per player, Human or Computer (ADR-159); the map's own difficulty is preselected. The
/// Tournaments tab (ADR-366) lists the tournament maps and templates, each with its mode line, the length as a stepper (a day a step up to 14
/// days, then a week a step up to 12 weeks) and the two players, Human or Computer (Here, LAN player or Computer in the lobby). For a
/// template (ADR-086): the size, the hero limit (the template's by default, ADR-068) and the players, "+" adding one and each row's "−" removing it
/// within the template's range, each human or computer, town (a crest), hero (a portrait, ADR-433), the start town's tier-1 dwelling (a human player with a picked
/// town, when the start zone gives none; RMG-7) and team (unless the template locks them); the map is generated on "Start" and, if it still has
/// problems, shown so the player can start it anyway or change something. The "×" in the top-right corner (or Escape) closes the screen. Raises <see cref="Started"/> with the ready state; the app then builds the session and the world. As a LAN host's lobby
/// (<see cref="Lan"/>, ADR-194) each colour a person may play is played here, by a LAN player or by the computer, and the chat sits beside it.
/// The screen lays its parts out and starts the game (ADR-454): the <see cref="MapList"/>, the players' <see cref="PlayerTable"/> filled by a
/// map's <see cref="ScenarioForm"/> or a template's <see cref="RandomMapForm"/>, the <see cref="TournamentLengthRow"/> and the
/// <see cref="GameOptionsForm"/>; the lobby is its LAN part.
/// </summary>
public partial class NewGameScreen : PanelContainer
{
    /// <summary>The width of an option row's label.</summary>
    internal const int LabelWidth = 120;

    private readonly MapList _maps = new();
    private readonly PlayerTable _table = new();
    private readonly ScenarioForm _scenario;
    private readonly RandomMapForm _random;
    private readonly TournamentLengthRow _length = new();
    private readonly GameOptionsForm _options = new();
    private readonly Label _title = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _summary = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = UiTheme.DimmedText };
    private readonly Label _description = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _playersHeading = new() { Text = "Players" };
    private readonly HSeparator _playersRule = new();
    private readonly Button _start = new Button { Text = "Start" }.WithIcon(UiIcon.Confirm, keepText: true);
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    /// <summary>The line on an arena's or a tournament's mode, under the map's name.</summary>
    private readonly Label _modeLine = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false };

    private RandomMapResult? _generated;
    private bool _busy;

    public NewGameScreen()
    {
        _scenario = new ScenarioForm(_table);
        _random = new RandomMapForm(_table);
        _maps.Chosen += Select;
        _maps.NoneShown += ShowNone;
        _maps.ViewChanged += view => MapListChanged?.Invoke(view);
        _table.ColourChanged += Changed;
        _scenario.TownChanged += Changed;
        _scenario.SeatChanged += LanSetupChanged;
        _random.Changed += Changed;
        _length.Changed += Changed;
        _options.Changed += Changed;
    }

    public event Action<GameState>? Started;

    /// <summary>The player closed the screen, back to the main menu (the "×", or Escape, which the app maps).</summary>
    public event Action? BackRequested;

    /// <summary>
    /// The player sorted or filtered the map lists (ADR-204): the app keeps the view in the settings file and hands it to <see cref="Bind"/> the
    /// next time.
    /// </summary>
    public event Action<MapListView>? MapListChanged;

    /// <summary>
    /// Binds the maps, the random map templates, the heroes a player of a town can pick and the tier-1 dwellings its start town can begin with
    /// (for the templates' hero and dwelling choices), and how the map lists are sorted and filtered (ADR-204; by name, every size, when null).
    /// </summary>
    public void Bind(
        IReadOnlyList<ScenarioChoice> choices,
        IReadOnlyList<RandomMapChoice>? templates = null,
        Func<string, IReadOnlyList<HeroDefinition>>? heroesOf = null,
        Func<string, IReadOnlyList<CreatureDefinition>>? tier1Of = null,
        MapListView? mapList = null)
    {
        _random.HeroesOf = heroesOf ?? (_ => []);
        _random.Tier1Of = tier1Of ?? (_ => []);
        _table.Lan = Lan;
        _maps.Bind(choices, templates ?? [], mapList ?? MapListView.Default);

        this.UseMenuPanel();
        var box = new VBoxContainer { CustomMinimumSize = UiSizes.Width(Lan is null ? 1240 : 1120) };
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(Lan is null ? box : WithChat(box));
        var heading = new Label { Text = Lan is null ? "New game" : "LAN game: you host", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", UiFonts.TitleSize);
        box.AddChild(HeadingRow(heading));
        if (Lan is not null)
        {
            AddLanRows(box);
        }

        box.AddChild(_maps.Tabs());
        box.AddChild(MapArea());
        box.AddChild(new HSeparator());
        box.AddChild(_options.Build(_random.HeroLimitRow(), _random.MonsterRow()));
        box.AddChild(new HSeparator());

        _start.Pressed += Start;
        box.AddChild(Screens.ButtonRow(_start));
        _start.CallDeferred(Control.MethodName.GrabFocus); // Enter starts (and the smoke scripts need no coordinates)
        box.AddChild(_status);
        _maps.Open();
    }

    /// <summary>The heading in the middle, the "×" that closes the screen in the top-right corner (ADR-225).</summary>
    private HBoxContainer HeadingRow(Label heading)
    {
        var row = new HBoxContainer();
        var close = Hud.Screens.CloseButton(() => BackRequested?.Invoke(), "Close (Esc)");
        var balance = new Control { CustomMinimumSize = close.CustomMinimumSize, MouseFilter = MouseFilterEnum.Ignore }; // keeps the heading centred
        close.MinimumSizeChanged += () => balance.CustomMinimumSize = new Vector2(close.CustomMinimumSize.X, 0);
        row.AddChild(balance);
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(heading);
        row.AddChild(close);
        return row;
    }

    /// <summary>The tab's maps on the left; the chosen map's name, size, description, random map settings and players on the right.</summary>
    private HBoxContainer MapArea()
    {
        var area = new HBoxContainer { CustomMinimumSize = UiSizes.Height(430) };
        area.AddThemeConstantOverride("separation", UiSpacing.Section);
        var listColumn = new VBoxContainer { CustomMinimumSize = UiSizes.Width(Lan is null ? 300 : 200) }; // the lobby's chat takes the room
        listColumn.AddThemeConstantOverride("separation", UiSpacing.Row);
        listColumn.AddChild(_maps.Controls());
        var listScroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        listScroll.AddChild(_maps.List);
        listColumn.AddChild(listScroll);
        area.AddChild(listColumn);
        area.AddChild(new VSeparator());

        var details = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        details.AddThemeConstantOverride("separation", UiSpacing.Row);
        _title.AddThemeFontSizeOverride("font_size", UiFonts.HeadingSize);
        details.AddChild(_title);
        details.AddChild(_summary);
        details.AddChild(_modeLine);
        details.AddChild(_description);
        details.AddChild(_random.SizeRow());
        details.AddChild(_length.Build());

        details.AddChild(_playersRule);
        details.AddChild(_playersHeading);
        var playersScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        _table.Grid.AddThemeConstantOverride("h_separation", Lan is null ? UiSpacing.Section : UiSpacing.Gap);
        _table.Grid.AddThemeConstantOverride("v_separation", UiSpacing.Row);
        var playersList = new VBoxContainer();
        playersList.AddThemeConstantOverride("separation", UiSpacing.Row);
        playersList.AddChild(_table.Grid);
        playersList.AddChild(_random.AddPlayerButton());
        playersScroll.AddChild(playersList);
        details.AddChild(playersScroll);
        area.AddChild(details);
        return area;
    }

    /// <summary>The tab shows no map: its name and why, and nothing to start.</summary>
    private void ShowNone(string title, string why)
    {
        _title.Text = title;
        _summary.Text = "";
        _description.Text = why;
        _description.Visible = true;
        _modeLine.Visible = false;
        _length.Row.Visible = false;
        _playersHeading.Visible = _playersRule.Visible = _summary.Visible = false;
        _start.Disabled = true;
        _random.Show(null);
        _status.Text = "";
        Changed();
        ClearPlayers();
    }

    private void Select(MapEntry entry)
    {
        _title.Text = entry.Name;
        _playersHeading.Visible = _playersRule.Visible = _summary.Visible = true;
        _start.Disabled = false;
        ShowPlayers();
    }

    /// <summary>What an arena map is, under the map's name (ADR-097).</summary>
    public const string ArenaLine =
        "Arena: day 1 is preparation (heroes move nearly without limit, towns build as much as they can pay). At the start of day 2 each side's "
        + "strongest hero meets at the combat place, and the winner of that one battle wins the game. Not ranked.";

    /// <summary>What a tournament is, under the map's name (ADR-366).</summary>
    public const string TournamentLine =
        "Tournament: each player builds up with one hero in a zone of their own, cut off from the other's, for the length set below. The day after "
        + "the last, the two heroes meet in one battle with no retreat and no surrender, and its winner wins the game. Not ranked.";

    private ScenarioChoice? SelectedMap => _maps.Selected?.Map;

    private RandomMapChoice? SelectedTemplate => _maps.Selected?.Template;

    private bool IsTournament => SelectedTemplate?.Tournament ?? _scenario.Tournament;

    private void ClearPlayers()
    {
        _table.Clear();
        _scenario.Clear();
        _random.Clear();
    }

    /// <summary>Shows the selected map's player slots (team boxes disabled when the map locks its teams), or the selected template's setup.</summary>
    private void ShowPlayers()
    {
        _status.Text = "";
        _modeLine.Visible = _length.Row.Visible = false;
        if (SelectedTemplate is { } template)
        {
            _description.Text = template.Description;
            _description.Visible = template.Description.Length > 0;
            var players = template.MinPlayers == template.Slots.Count ? $"{template.MinPlayers}" : $"{template.MinPlayers} to {template.Slots.Count}";
            _summary.Text = $"{(template.Tournament ? "Random tournament map" : "Random map")} · {players} players · sizes "
                            + string.Join(", ", template.Sizes.Select(size => $"{size}×{size}")) + TeamCounts(template.MinTeams, template.MaxTeams);
            _options.ShowDifficulty(Difficulty.Normal);
            _scenario.Clear();
            _random.Show(template);
            ShowMode(arena: false, template.Tournament);
            return;
        }

        _random.Show(null);
        Changed();
        ClearPlayers();
        if (SelectedMap is not { } map)
        {
            return;
        }

        MapPreview preview;
        try
        {
            preview = map.PreviewMap();
        }
        catch (Exception e) when (e is FormatException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            _status.Text = $"Cannot load {map.Name}: {e.Message}";
            return;
        }

        var levels = preview.Levels > 1 ? $", {preview.Levels} levels" : "";
        var people = preview.Players.Count(p => p.IsHuman);
        _summary.Text = $"{preview.Width}×{preview.Height}{levels} · {preview.Players.Count} players, {people} played by people"
                        + TeamCounts(preview.MinTeams, preview.MaxTeams);
        _description.Text = preview.Description;
        _description.Visible = preview.Description.Length > 0;
        _options.ShowDifficulty(preview.Difficulty ?? Difficulty.Normal); // the map's own difficulty, preselected
        _scenario.Show(preview);
        ShowMode(preview.Arena, preview.Tournament);
    }

    /// <summary>The mode line of an arena or a tournament (ADR-097, ADR-366), and a tournament's length row.</summary>
    private void ShowMode(bool arena, bool tournament)
    {
        _modeLine.Visible = arena || tournament;
        _modeLine.Text = tournament ? TournamentLine : ArenaLine;
        _length.Row.Visible = tournament;
    }

    /// <summary>The team counts a map or template allows (ADR-117), for the summary line: " · 2 teams", " · 2 to 4 teams"; empty without a limit.</summary>
    private static string TeamCounts(int? min, int? max) => (min, max) switch
    {
        (null, null) => "",
        ({ } a, { } b) when a == b => $" · {a} teams",
        ({ } a, null) => $" · at least {a} teams",
        (null, { } b) => $" · at most {b} teams",
        ({ } a, { } b) => $" · {a} to {b} teams",
    };

    /// <summary>A setting changed: a map generated with the old ones (shown for its problems) is dropped, and the lobby is shown the change.</summary>
    private void Changed()
    {
        _generated = null;
        _openConfirmed = false;
        _start.SetLabel("Start");
        LanSetupChanged();
    }

    private void Start()
    {
        if (_busy)
        {
            return;
        }

        if (_options.Read() is not { } chosen)
        {
            _status.Text = "Enter a numeric seed.";
            return;
        }

        if (LanStartProblem() is { } problem)
        {
            _status.Text = problem;
            return;
        }

        var options = WithLan(chosen with
        {
            Colours = _table.ChosenColours(),
            TournamentDays = IsTournament ? _length.Days : null,
        });
        if (SelectedTemplate is { } template)
        {
            StartRandom(template, options);
            return;
        }

        if (SelectedMap is not { } map)
        {
            _status.Text = "Choose a map.";
            return;
        }

        try
        {
            var state = map.Create(options with { StartTowns = _scenario.ChosenTowns() });
            if (!state.TeamsLocked)
            {
                state.Setup.AssignTeams(_scenario.Teams());
            }

            if (_table.ChosenHumans() is { } humans)
            {
                state.Setup.AssignControllers(humans);
            }

            if (TournamentRules.WhyNot(state) is { } notATournament)
            {
                _status.Text = notATournament; // the session would refuse it (ADR-366): two allies, a hero limit other than 1, ...
                return;
            }

            Started?.Invoke(state);
        }
        catch (Exception e) when (e is FormatException or NotSupportedException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _status.Text = e.Message;
        }
    }

    /// <summary>
    /// Generates the map, a frame after showing "Generating…" (it takes a moment on large maps). A map without problems starts at once; one with
    /// problems is shown, and "Start anyway" starts it.
    /// </summary>
    private async void StartRandom(RandomMapChoice template, GameOptions options)
    {
        if (_generated is { } shown)
        {
            Started?.Invoke(shown.State);
            return;
        }

        _busy = true;
        _status.Text = "Generating the map…";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            var result = template.Create(_random.Request(template, options));
            if (TournamentRules.WhyNot(result.State) is { } notATournament)
            {
                _status.Text = notATournament;
                return;
            }

            if (result.Problems.Count == 0)
            {
                Started?.Invoke(result.State);
                return;
            }

            _generated = result;
            _start.SetLabel("Start anyway");
            _status.Text = $"Every try of this seed left problems; the best map has: {string.Join(" ", result.Problems)} Start it anyway, or {(GameOptionsForm.ShowsSeed ? "change the seed" : "change a setting for another map")}.";
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            _status.Text = e.Message;
        }
        finally
        {
            _busy = false;
        }
    }
}
