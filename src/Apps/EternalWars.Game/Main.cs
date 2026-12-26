using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Data.Settings;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI;
using EternalWars.Godot.UI.Debugging;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Hud.ExchangeScreen;
using EternalWars.Godot.UI.Hud.HeroScreen;
using EternalWars.Godot.UI.Hud.TownScreen;
using EternalWars.Godot.UI.Setup;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// Game entry point: the main menu (ADR-101) and the new-game screen, then a <see cref="GameSession"/> wired to the 3D world view and the
/// HUD. This class only composes and maps input to commands; all rules live in core. One composer per area (ADR-452, as the editor's ADR-288)
/// wires it over the shared <see cref="GameParts"/>: <see cref="SessionComposer"/> (a game started, shown and left, run once a frame) with
/// <see cref="WorldComposer"/>, <see cref="HudComposer"/>, <see cref="BattleComposer"/> and <see cref="TownComposer"/>; the screens before a game
/// (<see cref="SetupComposer"/>), the settings, saves, LAN games, the replay viewer, campaigns and play-tests. The moves between them go through
/// <see cref="IGameFlow"/>, which this class hands to the composer that owns each.
/// </summary>
/// <remarks>
/// Run with <c>-- --new-game</c> to open on the new-game screen, with <c>-- --map=&lt;path&gt;</c> to offer an editor map first. The map's
/// clicks and keys are <see cref="AdventureInputController"/>'s (WASD/QE/wheel move the camera); battles open the 3D battle scene
/// (<see cref="BattleView3D"/>), whose input is <see cref="BattleInputController"/>'s. Here: F10 menu, F5/F9 quick save and load, Escape back
/// on the screens before a game.
/// </remarks>
public partial class Main : Node3D, IGameFlow
{
    private readonly GameParts _parts = new();
    private SettingsComposer _settings = null!;
    private SaveComposer _saves = null!;
    private SetupComposer _setup = null!;
    private NetworkComposer _network = null!;
    private ReplayComposer _replays = null!;
    private PlayTestComposer _playTest = null!;
    private PerfComposer _perf = null!;
    private SessionComposer _session = null!;
    private AudioComposer _audio = null!;

    public override void _ExitTree()
    {
        _parts.Autosaves.WaitForWrites(); // every autosave taken is written before the game quits (ADR-532)
        GameCursors.Release();
        EngineExit.FinalizeGarbage();
    }

    public override void _Ready()
    {
        EternalWars.Godot.Shared.Cameras.CameraActions.InstallDefaults();
        var interfaceSettings = SettingsFile.LoadInterface(SettingsComposer.SettingsPath);
        SettingsComposer.ApplyIconStyles(interfaceSettings); // before any screen loads an icon (ADR-421)
        TextTranslation.Use(LaunchArguments.Language ?? interfaceSettings.Language); // before any screen makes a line (ADR-496)
        UiFonts.Pairing = LaunchArguments.Fonts == "b" ? FontPairing.MarcellusFira : FontPairing.CinzelAlegreya; // the owner's pick (ADR-294)
        UiTheme.Apply(); // the shared margins and gaps (ADR-163), the look (ADR-191) and the fonts (ADR-294)
        TownScreenKeys.AddToInputMap(); // the town screen's keys (ADR-294)
        HeroScreenKeys.AddToInputMap(); // the hero screen's (ADR-407)
        ExchangeScreenKeys.AddToInputMap(); // the exchange screen's (ADR-407)
        AddChild(new TouchInput()); // a touch screen as the mouse: a long press opens the information window (ADR-190)
        var budget = _parts.Budget;
        budget.Visible = budget.LogNumbers = LaunchArguments.Budget; // the rendering budget, F3 (ADR-308)
        budget.Showing = _parts.BattleShown; // the budget log names the battle scene
        AddChild(budget);
        if (OS.IsDebugBuild())
            AddChild(new FpsOverlay());
        if (LaunchArguments.BudgetSize is var (width, _))
        {
            budget.RenderAt(width); // Keep the 3D budget independent of the window size.
        }

        if (AutoInput.FromLaunchArguments() is { } autoInput)
        {
            AddChild(autoInput);
        }

        if (LaunchArguments.ShowCursor)
        {
            AddChild(new CursorMirror()); // the cursor in Movie Maker's frames (ADR-553)
        }

        // A play-test's saves and autosaves are its own: they never replace the player's (ADR-267).
        _parts.SaveFolder = LaunchArguments.SavesPath
            ?? (LaunchArguments.PlayTest.Arguments is not null ? PlayTestComposer.PlayTestSaves : ProjectSettings.GlobalizePath(SaveComposer.SavesFolder));
        Compose();

        // The menu is above everything, also above the battle scene and its HUD, so saving works in battle too (GameScreens).
        _parts.Screens = new GameScreens(this, () => _parts.Playing);
        _parts.Screens.Build();
        _saves.BindMenu();
        _settings.Load();
        _audio.Start(); // the sound (ADR-486), once the volumes are loaded
        GetTree().AutoAcceptQuit = false;
        GetWindow().CloseRequested += () => _parts.Audio.Quit();
        _settings.AudioChanged += _audio.Apply;
        if (LaunchArguments.UiSample)
        {
            var sample = new CanvasLayer { Name = "UiSample", Layer = 5 };
            AddChild(sample);
            sample.AddChild(new EternalWars.Godot.UI.Debugging.UiStyleSample { Fill = LaunchArguments.UiSampleFill }); // the procedural panel style on trial
        }
        else if (LaunchArguments.ReplayPath is { } replay)
        {
            _replays.ShowReplays();
            _replays.Watch(replay, null);
        }
        else if (LaunchArguments.Join is { } address)
        {
            _network.JoinGame(address);
        }
        else if (LaunchArguments.Host)
        {
            _network.HostLobby(saved: false);
        }
        else if (LaunchArguments.PerfReport is { } report && LaunchArguments.MapPath is { } timed)
        {
            _perf.StartProbe(timed, report); // the game's timing on the --map= (ADR-472)
        }
        else if (LaunchArguments.PlayTest is var (test, error) && (test is not null || error is not null))
        {
            _playTest.StartPlayTest(test, error); // from the map editor's Test (ADR-267)
        }
        else if (LaunchArguments.NewGame)
        {
            _setup.ShowNewGame();
        }
        else
        {
            _setup.ShowMainMenu();
        }
    }

    /// <summary>The composers, each over the shared parts (ADR-452); a composer gets those it calls, and the others' moves through <see cref="IGameFlow"/>.</summary>
    private void Compose()
    {
        _parts.Root = this;
        var hud = new HudComposer(_parts);
        var world = new WorldComposer(_parts);
        var town = new TownComposer(_parts);
        _settings = new SettingsComposer(_parts, hud);
        var battle = new BattleComposer(_parts, _settings);
        var campaigns = new CampaignComposer(_parts, this);
        _replays = new ReplayComposer(_parts, this, _settings);
        _network = new NetworkComposer(_parts, this);
        _saves = new SaveComposer(_parts, this, _network);
        _setup = new SetupComposer(_parts, this, _settings, _saves, campaigns, _replays);
        _playTest = new PlayTestComposer(_parts, this);
        _perf = new PerfComposer(_parts, this);
        _audio = new AudioComposer(_parts);
        _session = new SessionComposer(_parts, this, world, hud, battle, town, _settings, _saves, _network, _replays, campaigns, _audio);
    }

    void IGameFlow.ShowMainMenu() => _setup.ShowMainMenu();

    void IGameFlow.ShowMultiplayer() => _network.ShowMultiplayer();

    void IGameFlow.BindNewGame(NewGameScreen setup) => _setup.BindNewGame(setup);

    void IGameFlow.ShowSavedGame(LanHosting? lan, LoadedSave? loaded, Action<SavedGameScreen>? wire, string note) =>
        _saves.ShowSavedGame(lan, loaded, wire, note);

    void IGameFlow.StartGame(GameState state) => _session.StartGame(state);

    void IGameFlow.BeginGame(GameSession session, MapDocument initialMap, bool resume) => _session.BeginGame(session, initialMap, resume);

    void IGameFlow.LeaveGame() => _session.LeaveGame();

    /// <summary>
    /// Once a frame: the autosaves' failures, a LAN game's lobby, joins, commands and chat (ADR-192, ADR-194), then the replay viewer's record
    /// (ADR-164) or the game's director (ADR-222).
    /// </summary>
    public override void _Process(double delta)
    {
        _saves.ReportAutosaveFailures();
        _network.Poll(delta); // a LAN game's lobby, joins, commands and chat (ADR-192, ADR-194)
        if (!_parts.Playing)
        {
            _replays.Process(delta); // the replay viewer runs the record, not the AI or the clock (ADR-164)
            return;
        }

        _session.Process(delta);
    }

    /// <summary>
    /// Alt+Enter switches the window mode; F3 shows the rendering budget overlay (ADR-308). A deployment drag ends where the button is let go, even over the HUD (which would otherwise take the
    /// release).
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        // Alt+Enter switches the window mode (ADR-186) wherever the focus is, a text field included.
        if (WindowModes.IsToggleKey(@event))
        {
            GetViewport().SetInputAsHandled();
            _settings.ToggleWindowMode();
            return;
        }

        // F3 shows the rendering budget overlay (ADR-308) on every screen.
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F3 })
        {
            GetViewport().SetInputAsHandled();
            _parts.Budget.Toggle();
            return;
        }

        if (_parts.BattleInput is not null && _parts.BattleInput.HandleRelease(@event))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        var parts = _parts;
        if (@event is InputEventKey { Pressed: true, Echo: false } hotkey && HandleSaveKey(hotkey.Keycode))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (parts.Playing && parts.Context is not null && !parts.Menu.Visible && !parts.Battle.IsOpen
            && parts.MapInput.TryStop(@event))
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } && parts.Screens.GoBack())
        {
            GetViewport().SetInputAsHandled();
            return;
        }

        if (!parts.Playing && parts.Context is not null && !parts.Menu.Visible && _replays.HandleInput(@event))
        {
            return;
        }

        if (parts.Context is null || parts.Menu.Visible || parts.AutoCombat?.Visible == true || parts.ShowingComputerMoves
            || parts.Director?.HasTurnToShow == true || parts.Director?.HandOver is not null)
        {
            return;
        }

        if (parts.Battle.IsOpen)
        {
            // The chat in a LAN battle, while Enter does not start the battle or leave its result.
            if ((parts.Battle.Deployer is null && parts.Battle.Result is null && HandleChatKey(@event)) || parts.BattleInput!.Handle(@event))
            {
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (HandleChatKey(@event) || parts.MapInput.Handle(@event))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>F10 menu, F5 quick save, F9 quick load; they work on the adventure map and in battle.</summary>
    private bool HandleSaveKey(Key key)
    {
        switch (key)
        {
            case Key.F10:
                _parts.Menu.Toggle();
                return true;
            case Key.F5 when _parts.Context is not null && _parts.Playing:
                _saves.Save(GameSaves.QuickSaveName);
                return true;
            case Key.F9 when _parts.Context is not null && _parts.Playing && _parts.Session.State.Battle is null && _parts.BattleShown() is null:
                _saves.QuickLoad();
                return true;
            default:
                return false;
        }
    }

    /// <summary>A LAN game's Enter: the chat line takes the keys (not while a screen hides it).</summary>
    private bool HandleChatKey(InputEvent @event)
    {
        if (_parts.Chat is not { IsWriting: false, Visible: true } chat || @event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter })
        {
            return false;
        }

        chat.StartWriting();
        return true;
    }
}
