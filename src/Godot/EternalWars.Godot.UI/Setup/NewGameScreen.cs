using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// New-game setup (ADR-201): one searchable list across scenarios, random maps, arenas, tournaments and campaign maps, with category and size filters
/// and saved sorting (ADR-204); the chosen map's terrain preview, objectives, setup summary and players appear on the right. The game options under
/// them (ADR-225) include fog of war
/// (Permanent reveal or Refog) with the hero limit beside it, the difficulty as five chess-piece buttons, the turn timer as a checkbox with its
/// minutes, and the seed in debug builds only (a release build draws one for every game). Each player has a colour (a swatch: picking another
/// player's colour swaps the two). For a map: its players, with teams unless the map locks them (ADR-032), the town as a crest where the map
/// leaves it open; on an arena map each player may be Human or Computer (ADR-159); the map's own difficulty is preselected. An arena or tournament
/// map shows its match length, win condition and allowed choices beside the player rows; Tournament also lists its restrictions (ADR-366). A
/// tournament map (ADR-366) has the length as a stepper (a day a step up to 14
/// days, then a week a step up to 12 weeks) and the two players, Human or Computer (Here, LAN player or Computer in the lobby). For a
/// template (ADR-086): the size, the hero limit (the template's by default, ADR-068) and the players, "+" adding one and each row's "−" removing it
/// within the template's range, each human or computer, town (a crest), hero (a portrait, ADR-433), the start town's tier-1 dwelling (a human player with a picked
/// town, when the start zone gives none; RMG-7) and team (unless the template locks them); the map is generated on "Start", off the main
/// thread behind a loading screen with Cancel (ADR-540), and, if it still has problems, shown so the player can start it anyway or change something. The "×" in the top-right corner (or Escape) closes the screen. Raises <see cref="Started"/> with the ready state; the app then builds the session and the world. As a LAN host's lobby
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
    private readonly Label _objectives = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false, Modulate = UiTheme.DimmedText };
    private readonly Label _description = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer _matchDetails = new() { Visible = false };
    private readonly Label _arenaLength = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false };
    private readonly Label _winCondition = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _allowedChoices = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer _tournamentRestrictions = new() { Visible = false };
    private readonly TextureRect _mapPreview = new()
    {
        CustomMinimumSize = UiSizes.Size(190, 130),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        Visible = false,
    };
    private readonly Label _previewPlaceholder = new()
    {
        Text = Texts.Key("maps.preview.choose"),
        CustomMinimumSize = UiSizes.Width(190),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        Visible = false,
    };
    private readonly Label _playersHeading = new() { Text = Texts.Key("setup.players") };
    private readonly HSeparator _playersRule = new();
    private readonly Button _start = new Button { Text = Texts.Key("common.start") }.WithIcon(UiIcon.Confirm, keepText: true);
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    private RandomMapResult? _generated;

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

    public LoadingScreen? Loading { get; set; }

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
        FitToViewport();
        GetViewport().SizeChanged += FitToViewport;
        TreeExiting += () => GetViewport().SizeChanged -= FitToViewport;
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(Lan is null ? box : WithChat(box));
        var heading = new Label { Text = Lan is null ? Texts.Key("setup.new-game.new-game")
            : Texts.Key("setup.new-game.lan-host"), HorizontalAlignment = HorizontalAlignment.Center };
        heading.ThemeTypeVariation = UiTheme.TitleLabel;
        box.AddChild(HeadingRow(heading));

        // Only the form scrolls. A long map description or expanded rules cannot push Start under the status bar.
        var scroll = new ScrollContainer { FollowFocus = true, SizeFlagsVertical = SizeFlags.ExpandFill };
        var form = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        form.AddThemeConstantOverride("separation", UiSpacing.Gap);
        scroll.AddChild(form);
        box.AddChild(scroll);
        if (Lan is not null)
        {
            AddLanRows(form);
        }

        form.AddChild(MapArea());
        var advanced = _options.Build();
        form.AddChild(advanced);
        _options.Details.Toggled += visible =>
        {
            if (visible)
            {
                scroll.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, advanced);
            }
        };
        box.AddChild(new HSeparator());

        _start.Pressed += Start;
        var footer = Screens.ButtonRow(_options.Details, _start);
        _status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _options.Details.AddSibling(_status);
        box.AddChild(footer);
        _start.CallDeferred(Control.MethodName.GrabFocus); // Enter starts (and the smoke scripts need no coordinates)
        _maps.Open();
    }

    private void FitToViewport()
    {
        var width = Lan is null ? 1360 : 1320 + UiSpacing.Gap * 2 + UiSizes.LobbyChatSize.X;
        var preferred = UiSizes.Size(width + 2 * UiSpacing.ScreenPadding, Lan is null ? 840 : 940);
        CustomMinimumSize = preferred.Min(GetViewportRect().Size - UiSizes.Height(StatusBar.Height));
    }

    /// <summary>The heading in the middle, the "×" that closes the screen in the top-right corner (ADR-225).</summary>
    private HBoxContainer HeadingRow(Label heading)
    {
        var row = new HBoxContainer();
        var close = Hud.Screens.CloseButton(() => BackRequested?.Invoke(), Texts.Line("common.close-esc"));
        var balance = new Control { CustomMinimumSize = close.CustomMinimumSize, MouseFilter = MouseFilterEnum.Ignore }; // keeps the heading centred
        close.MinimumSizeChanged += () => balance.CustomMinimumSize = new Vector2(close.CustomMinimumSize.X, 0);
        row.AddChild(balance);
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(heading);
        row.AddChild(close);
        return row;
    }

    /// <summary>The searchable map list on the left; its preview, setup summary and player choices on the right.</summary>
    private HBoxContainer MapArea()
    {
        var area = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        area.AddThemeConstantOverride("separation", UiSpacing.Section);
        var listColumn = new VBoxContainer { CustomMinimumSize = UiSizes.Width(Lan is null ? 216 : 200) }; // the lobby's chat takes the room
        listColumn.AddThemeConstantOverride("separation", UiSpacing.Row);
        listColumn.AddChild(_maps.Controls());
        var listScroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
        };
        listScroll.AddChild(_maps.List);
        listColumn.AddChild(listScroll);
        area.AddChild(listColumn);
        area.AddChild(new VSeparator());

        var details = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        details.AddThemeConstantOverride("separation", UiSpacing.Row);
        var selection = new HBoxContainer();
        selection.AddThemeConstantOverride("separation", UiSpacing.Gap);
        var preview = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        preview.AddChild(_mapPreview);
        preview.AddChild(_previewPlaceholder);
        selection.AddChild(preview);
        var summary = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        summary.AddThemeConstantOverride("separation", UiSpacing.Row);
        _title.ThemeTypeVariation = UiTheme.HeadingLabel;
        summary.AddChild(_title);
        summary.AddChild(_summary);
        summary.AddChild(_objectives);
        summary.AddChild(_description);
        selection.AddChild(summary);
        details.AddChild(selection);
        details.AddChild(_random.Settings());

        details.AddChild(_playersRule);
        details.AddChild(_playersHeading);
        var playersScroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            CustomMinimumSize = UiSizes.Size(320, 158),
            FollowFocus = true,
        };
        _table.Grid.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
        _table.Grid.AddThemeConstantOverride("v_separation", UiSpacing.Row);
        var playersList = new VBoxContainer();
        playersList.AddThemeConstantOverride("separation", UiSpacing.Row);
        playersList.AddChild(_table.Grid);
        playersList.AddChild(_random.AddPlayerButton());
        playersScroll.AddChild(playersList);
        var playersAndMatch = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        playersAndMatch.AddThemeConstantOverride("separation", UiSpacing.Section);
        var playerColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        playerColumn.AddThemeConstantOverride("separation", UiSpacing.Section);
        playerColumn.AddChild(playersScroll);
        playersAndMatch.AddChild(playerColumn);
        _matchDetails.CustomMinimumSize = UiSizes.Width(270);
        _matchDetails.AddThemeConstantOverride("separation", UiSpacing.Row);
        _matchDetails.AddChild(new Label { Text = Texts.Key("setup.match.length"), ThemeTypeVariation = UiTheme.HeadingLabel });
        _matchDetails.AddChild(_arenaLength);
        _matchDetails.AddChild(_length.Build());
        _matchDetails.AddChild(new Label { Text = Texts.Key("setup.match.win-condition"), ThemeTypeVariation = UiTheme.HeadingLabel });
        _matchDetails.AddChild(_winCondition);
        _matchDetails.AddChild(new Label { Text = Texts.Key("setup.match.allowed-choices"), ThemeTypeVariation = UiTheme.HeadingLabel });
        _matchDetails.AddChild(_allowedChoices);
        _tournamentRestrictions.AddThemeConstantOverride("separation", UiSpacing.Row);
        _tournamentRestrictions.AddChild(new Label { Text = Texts.Key("setup.tournament.restrictions"), ThemeTypeVariation = UiTheme.HeadingLabel });
        _tournamentRestrictions.AddChild(new Label { Text = Texts.Key("setup.tournament.restrictions.detail"), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        playerColumn.AddChild(_tournamentRestrictions);
        playersAndMatch.AddChild(_matchDetails);
        details.AddChild(playersAndMatch);
        area.AddChild(details);
        return area;
    }

    /// <summary>The filters show no map: the category and reason, with nothing to start.</summary>
    private void ShowNone(string title, string why)
    {
        _title.Text = title;
        _summary.Text = "";
        _objectives.Text = "";
        _objectives.Visible = false;
        _description.Text = why;
        _description.Visible = true;
        ShowMapPreview(null);
        _matchDetails.Visible = false;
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
        _summary.Text = "";
        _description.Text = "";
        _description.Visible = false;
        _objectives.Text = "";
        _objectives.Visible = false;
        _matchDetails.Visible = false;
        _arenaLength.Visible = _length.Row.Visible = false;
        if (SelectedTemplate is { } template)
        {
            ShowMapPreview(null, generatedOnStart: true);
            // The fairness measures the template does not enforce (ADR-550) follow its description.
            _description.Text = string.Join(" ", new[] { Texts.Shown(template.Description), template.Fairness }.Where(t => t.Length > 0));
            _description.Visible = _description.Text.Length > 0;
            var players = template.MinPlayers == template.Slots.Count ? $"{template.MinPlayers}"
                : Texts.Line("setup.new-game.players-range", ("low", template.MinPlayers), ("high", template.Slots.Count));
            _summary.Text = Texts.Line(template.Tournament ? Texts.Key("setup.new-game.random-tournament-summary")
                : Texts.Key("setup.new-game.random-summary"), ("players", players),
                    ("sizes", string.Join(", ", template.Sizes.Select(size => $"{size}×{size}")) + TeamCounts(template.MinTeams, template.MaxTeams)));
            _options.ShowDifficulty(Difficulty.Normal);
            _scenario.Clear();
            _random.Show(template);
            ShowMode(arena: false, template.Tournament, randomTemplate: true);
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
        catch (Exception e) when (e is FormatException or NotSupportedException or IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            _status.Text = Texts.Line("maps.cannot-load", ("name", map.Name), ("reason", e.Message));
            _summary.Visible = false;
            _playersHeading.Visible = _playersRule.Visible = false;
            _start.Disabled = true;
            ShowMapPreview(null);
            return;
        }

        _summary.Visible = true;
        ShowMapPreview(preview);
        var levels = preview.Levels > 1 ? ", " + Texts.Line("setup.new-game.levels", ("levels", preview.Levels)) : "";
        var people = preview.Players.Count(p => p.IsHuman);
        _summary.Text = Texts.Line("setup.new-game.map-summary", ("width", preview.Width), ("height", preview.Height), ("levels", levels),
            ("players", preview.Players.Count), ("people", people))
                        + TeamCounts(preview.MinTeams, preview.MaxTeams);
        if (!preview.Arena && !preview.Tournament)
        {
            var objectives = preview.Objectives.Select(objective => Texts.Line(
                objective.Victory ? "maps.objective.victory" : "maps.objective.defeat", ("objective", objective.Text))).ToList();
            if (objectives.Count == 0)
            {
                objectives.Add(Texts.Key(preview.StandardVictory ? "maps.objective.standard" : "maps.objective.none"));
            }

            _objectives.Text = string.Join("\n", objectives);
            _objectives.Visible = true;
        }

        _description.Text = preview.Description;
        _description.Visible = preview.Description.Length > 0;
        _options.ShowDifficulty(preview.Difficulty ?? Difficulty.Normal); // the map's own difficulty, preselected
        _scenario.Show(preview);
        ShowMode(preview.Arena, preview.Tournament, randomTemplate: false);
    }

    private void ShowMapPreview(MapPreview? preview, bool generatedOnStart = false)
    {
        _mapPreview.Texture = null;
        if (preview is null)
        {
            _mapPreview.Visible = false;
            _previewPlaceholder.Visible = generatedOnStart;
            _previewPlaceholder.Text = Texts.Key(generatedOnStart ? "maps.preview.generated" : "maps.preview.choose");
            return;
        }

        if (preview.SurfaceTerrain.Count != preview.Width * preview.Height || preview.Width < 1 || preview.Height < 1)
        {
            _mapPreview.Visible = false;
            _previewPlaceholder.Visible = true;
            _previewPlaceholder.Text = Texts.Key("maps.preview.unavailable");
            return;
        }

        var image = Image.CreateEmpty(preview.Width, preview.Height, false, Image.Format.Rgba8);
        for (var index = 0; index < preview.SurfaceTerrain.Count; index++)
        {
            image.SetPixel(index % preview.Width, index / preview.Width, Palette.ForTerrain(preview.SurfaceTerrain[index]));
        }

        _mapPreview.Texture = ImageTexture.CreateFromImage(image);
        _mapPreview.Visible = true;
        _previewPlaceholder.Visible = false;
    }

    /// <summary>The match details for an arena or a tournament (ADR-097, ADR-366).</summary>
    private void ShowMode(bool arena, bool tournament, bool randomTemplate)
    {
        _matchDetails.Visible = arena || tournament;
        _arenaLength.Text = Texts.Key("setup.arena.length");
        _arenaLength.Visible = arena;
        _length.Row.Visible = tournament;
        _winCondition.Text = Texts.Key("setup.match.win-condition.detail");
        _allowedChoices.Text = Texts.Key(randomTemplate ? "setup.match.choices.template" : "setup.match.choices.scenario");
        _tournamentRestrictions.Visible = tournament;
    }

    /// <summary>The team counts a map or template allows (ADR-117), for the summary line: " · 2 teams", " · 2 to 4 teams"; empty without a limit.</summary>
    private static string TeamCounts(int? min, int? max) => (min, max) switch
    {
        (null, null) => "",
        ({ } a, { } b) when a == b => " · " + Texts.Line("setup.new-game.teams", ("teams", a)),
        ({ } a, null) => " · " + Texts.Line("setup.new-game.teams-least", ("teams", a)),
        (null, { } b) => " · " + Texts.Line("setup.new-game.teams-most", ("teams", b)),
        ({ } a, { } b) => " · " + Texts.Line("setup.new-game.teams-range", ("low", a), ("high", b)),
    };

    /// <summary>A setting changed: a map generated with the old ones (shown for its problems) is dropped, and the lobby is shown the change.</summary>
    private void Changed()
    {
        CancelGeneration(); // a map being made with the old settings is given up
        _generated = null;
        _openConfirmed = false;
        _start.SetLabel(Texts.Key("common.start"));
        LanSetupChanged();
    }

    private void Start()
    {
        if (_generation.Running)
        {
            return; // one map at a time (ADR-540)
        }

        if (_options.Read() is not { } chosen)
        {
            _status.Text = Texts.Key("setup.new-game.numeric-seed");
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
            _status.Text = Texts.Key("setup.new-game.choose-map");
            return;
        }

        try
        {
            Loading?.Begin(Texts.Shown(map.Name), $"{map.Width} × {map.Height}   ·   {_options.Difficulty.Name()}");
            Loading?.Stage(Texts.Line("loading.map"), 0.06f);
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
                Loading?.Clear();
                _status.Text = notATournament.Text; // the session would refuse it (ADR-366): two allies, a hero limit other than 1, ...
                return;
            }

            Started?.Invoke(state);
        }
        catch (Exception e) when (e is FormatException or NotSupportedException or IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            Loading?.Clear();
            _status.Text = e.Message;
        }
    }
}
