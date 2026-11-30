using EternalWars.Core.Data.Records;
using EternalWars.Core.Data.Settings;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.UI;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Setup;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The game app's menu and files (composition): the F10 menu with its settings (speeds, tooltips, layout, auto combat), save and load (ADR-058)
/// with F5 quick save and F9 quick load, the autosave slots, and the ranking and replay of a finished game (ADR-101). A save with several
/// people's colours asks who plays them from now on; a LAN client saves the host's record of the game (ADR-196).
/// </summary>
public partial class Main
{
    private const string SavesFolder = "user://saves";

    private const string ReplaysFolder = "user://replays";

    /// <summary>The maps that ship with the game (by name); every other hand-made map is "custom" in the ranking (ADR-101).</summary>
    private static readonly HashSet<string> ShippedMaps = ["Demo Valley", "Two Towns", EmberMarchScenario.Name, .. ArenaScenarios.All.Select(a => a.Name)];

    private void KeepSettings()
    {
        try
        {
            SettingsFile.Save(_settingsPath, _speeds, _interface, _layout);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _menu.SetMessage($"Could not keep the settings: {e.Message}");
        }
    }

    /// <summary>The speed settings changed, in the menu or the battle's combat settings: applied at once and kept.</summary>
    private void ChangeSpeeds(SpeedSettings speeds)
    {
        _speeds = speeds;
        ApplySpeeds();
        _menu.ShowSpeeds(speeds);
        ShowCombatSettings();
        KeepSettings();
    }

    /// <summary>The battle's combat settings window (ADR-314) shows the battle's speed, grid and reach as they are now.</summary>
    private void ShowCombatSettings()
    {
        if (IsInstanceValid(_battleHud))
        {
            _battleHud.CombatSettings.ShowSettings(_speeds.Battle, _interface.BattleGrid, _interface.BattleReach);
        }
    }

    /// <summary>The settings file: the launch argument's, else the user folder's.</summary>
    private static string SettingsPath =>
        LaunchArguments.SettingsPath ?? Path.Combine(ProjectSettings.GlobalizePath("user://"), SettingsFile.FileName);

    /// <summary>
    /// The looks of the icons drawn both ways and of the cursors (ADR-421). The cursors change at once; screens built before keep the icons they
    /// have until they are built again.
    /// </summary>
    private static void ApplyIconStyles(InterfaceSettings settings)
    {
        IconLibrary.Icons = settings.Icons;
        IconLibrary.Cursors = settings.Cursors;
    }

    /// <summary>The interface settings changed, in the menu, the battle's combat settings or by Alt+Enter: applied at once and kept.</summary>
    private void ChangeInterface(InterfaceSettings settings)
    {
        _interface = settings;
        _info.Detailed = settings.DetailedTooltips;
        ApplyIconStyles(settings);
        WindowModes.Apply(settings.Window);
        ApplyUiScale();
        EternalWars.Godot.UI.Widgets.BevelFrame.Opacity = settings.Normalized().PanelOpacityPercent / 100f; // the HUD's panels (ADR-310)
        if (_context is not null)
        {
            _context.FogLook = settings.Fog;
            _context.ShowGrid = settings.ShowGrid;
            _context.GroundClutter = settings.GroundClutter;
        }

        if (IsInstanceValid(_battle))
        {
            _battle.ShowGrid = settings.BattleGrid;
            _battle.ShowReach = settings.BattleReach;
        }

        _menu.ShowInterface(settings);
        ShowCombatSettings();
        KeepSettings();
    }

    /// <summary>
    /// The UI scale (ADR-309), like the map editor's: the screens' 2D parts drawn larger, the 3D views at the window's own pixels; lowered on a
    /// small window so the HUD still fits (<see cref="InterfaceSettings.ScaleFor"/>).
    /// </summary>
    private void ApplyUiScale()
    {
        var window = GetWindow();
        window.ContentScaleFactor = _interface.ScaleFor(window.Size.X, window.Size.Y);
    }

    /// <summary>Alt+Enter: the other window mode, shown in the menu too.</summary>
    private void ToggleWindowMode()
    {
        ChangeInterface(_interface.WithWindowToggled());
        _menu.ShowInterface(_interface);
    }

    /// <summary>
    /// The start of a turn goes into the two autosave slots, this turn's and the previous turn's, when <see cref="AutosaveSchedule"/> says. The
    /// game is read here, on the game's thread; the file is written on a task (P27), and a write that failed is said once a frame
    /// (<see cref="ReportAutosaveFailures"/>).
    /// </summary>
    private void Autosave() => _autosaves.Write(_saveFolder, GameSaves.AutosaveSnapshot(_initialMap, _session, _generated, _campaign?.Record));

    /// <summary>Writes the autosaves in the order they were taken, off the game's thread (P27).</summary>
    private readonly AutosaveWriter _autosaves = new();

    /// <summary>Once a frame: an autosave whose file could not be written is said on the status line, as when it was written in the frame.</summary>
    private void ReportAutosaveFailures()
    {
        while (_autosaves.TryTakeFailure(out var failure))
        {
            if (failure is not (IOException or UnauthorizedAccessException))
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failure);
            }

            if (IsInstanceValid(_status))
            {
                _status.Text = $"Autosave failed: {failure.Message}";
            }
        }
    }

    /// <summary>The save folder once the autosaves taken so far are written: what is listed, loaded or deleted there is what the player saw last.</summary>
    private string SettledSaveFolder()
    {
        _autosaves.WaitForWrites();
        return _saveFolder;
    }

    // Save and load (ADR-058) ---------------------------------------------------------------------

    /// <summary>The menu is above everything, also above the battle scene and its HUD, so saving works in battle too (<see cref="GameScreens"/>).</summary>
    private void BuildMenu()
    {
        _screens = new GameScreens(this, () => Playing);
        _screens.Build();
        _menu = _screens.Menu;
        _menu.Bind(() => SaveItems(GameSaves.List(SettledSaveFolder())), path =>
        {
            _autosaves.WaitForWrites();
            GameSaves.Delete(path);
        });
        _menu.SaveRequested += name => Save(name);
        _menu.LoadRequested += Load;
        _menu.MainMenuRequested += ShowMainMenu;
        _menu.Opened += () => _menu.ShowAutoCombat(
            AutoCombatSettingPlayer() is { } player ? _session.State.GetPlayer(player).Name : null,
            AutoCombatSettingPlayer() is { } shown ? (int)_session.State.GetPlayer(shown).AutoCombat : 0);
        _menu.AutoCombatSelected += mode =>
        {
            if (AutoCombatSettingPlayer() is { } player)
            {
                var result = _session.Execute(new SetAutoCombatCommand(player, (AutoCombatMode)mode));
                _menu.SetMessage(result.IsAccepted ? $"Auto combat: {(AutoCombatMode)mode}." : $"Refused: {result.Error}");
            }
        };

        // The speed settings (ADR-090, UI-1) live in the settings file, not in the game.
        _settingsPath = SettingsPath;
        _speeds = SettingsFile.Load(_settingsPath);
        _menu.ShowSpeeds(_speeds);
        _menu.SpeedsChanged += ChangeSpeeds;

        // "Detailed tooltips" (ADR-154): the information windows' formulas and numbers, kept with the speeds.
        _interface = SettingsFile.LoadInterface(_settingsPath);
        WindowModes.Apply(_interface.Window); // the window mode (ADR-186), at start and whenever it changes
        ApplyUiScale();
        EternalWars.Godot.UI.Widgets.BevelFrame.Opacity = _interface.PanelOpacityPercent / 100f; // the HUD's panels (ADR-310)
        // A smaller window may need a smaller scale. Setting the factor fires the signal once more; the size is the same, so is the factor.
        GetWindow().SizeChanged += ApplyUiScale;
        AddChild(_info);
        _info.Detailed = _interface.DetailedTooltips;
        _menu.ShowInterface(_interface);
        _menu.InterfaceChanged += ChangeInterface;

        // The layout (ADR-156): applied at once to the map's HUD and the battle's, kept with the other settings.
        _layout = SettingsFile.LoadLayout(_settingsPath);
        _menu.ShowLayout(_layout);
        _menu.LayoutChanged += layout =>
        {
            _layout = layout;
            if (IsInstanceValid(_hud))
            {
                _hud.ApplyLayout(layout);
            }

            if (IsInstanceValid(_battleHud))
            {
                _battleHud.Layout = layout;
            }

            PlaceCheats();
            KeepSettings();
        };
    }

    /// <summary>The save menu's and the replay list's lines for a folder's files.</summary>
    private static List<SaveItem> SaveItems(IReadOnlyList<SaveEntry> entries) =>
        SaveSlotText.Lines(entries).Select(l => new SaveItem(l.Path, l.Label, l.Name, l.Loadable)).ToList();

    /// <summary>
    /// Whose auto combat setting the menu shows (ADR-090): the human in the battle against the computer, else the current player if human; null
    /// before a game or on a computer's turn.
    /// </summary>
    private PlayerId? AutoCombatSettingPlayer() =>
        _context is null || !Playing ? null
        : _session.Battles.AutoCombatPlayer() ?? (_session.State.CurrentPlayer.IsHuman ? _session.State.CurrentPlayer.Id : null);

    /// <summary>F10 menu, F5 quick save, F9 quick load; they work on the adventure map and in battle.</summary>
    private bool HandleSaveKey(Key key)
    {
        switch (key)
        {
            case Key.F10:
                _menu.Toggle();
                return true;
            case Key.F5 when _context is not null && Playing:
                Save(GameSaves.QuickSaveName);
                return true;
            case Key.F9:
                if (File.Exists(GameSaves.PathFor(SettledSaveFolder(), GameSaves.QuickSaveName)))
                {
                    Load(GameSaves.PathFor(_saveFolder, GameSaves.QuickSaveName), ask: false);
                }
                else
                {
                    _status?.SetText("There is no quick save.");
                }

                return true;
            default:
                return false;
        }
    }

    private void Save(string name)
    {
        if (_client is { } client)
        {
            // A LAN client's save is the host's whole record of the game (ADR-196), which loads on one computer.
            _menu.SetMessage("Asking the host for the game…");
            client.RequestRecord(name.Trim(), (record, error) =>
            {
                try
                {
                    Report(record is null ? $"Could not save: {error}" : $"Saved '{Path.GetFileName(GameSaves.SaveRecord(_saveFolder, name, record))[..^GameRecordSerializer.SaveExtension.Length]}'.");
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Report($"Could not save: {e.Message}");
                }
            });
            return;
        }

        try
        {
            GameSaves.Save(_saveFolder, name, _initialMap, _session, _generated, _campaign?.Record);
            _menu.SetMessage($"Saved '{name}'.");
            _status.Text = $"Saved '{name}'.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _menu.SetMessage($"Could not save: {e.Message}");
        }
    }

    /// <summary>The save menu's message and the status line, for an answer that comes later (a LAN client's save).</summary>
    private void Report(string text)
    {
        _menu.SetMessage(text);
        Tell(text);
    }

    private void Load(string path) => Load(path, ask: true);

    /// <summary>
    /// Loads a save. One with several people's colours still in the game asks who plays them from now on (<paramref name="ask"/>, ADR-196; F9's
    /// quick load does not: everyone plays here, as saved); one with a single person goes on at once.
    /// </summary>
    private void Load(string path, bool ask)
    {
        _autosaves.WaitForWrites();
        if (GameSaves.TryLoad(path, GameContent.All, out var error) is not { } loaded)
        {
            _menu.SetMessage($"Could not load: {error}");
            return;
        }

        GoOn(loaded, ask);
    }

    /// <summary>
    /// The main menu's Continue: the newest save that loads (ADR-232). The newer ones that did not are named on the status line or the saved-game
    /// screen; when none loads, the save menu opens and says why.
    /// </summary>
    private void Continue()
    {
        if (GameSaves.LoadNewest(GameSaves.List(SettledSaveFolder()), GameContent.All, out var skipped) is not { } loaded)
        {
            _menu.Open();
            _menu.SetMessage($"Could not load: {SaveSlotText.Skipped(skipped)}");
            return;
        }

        GoOn(loaded, ask: true, SaveSlotText.Skipped(skipped));
    }

    /// <summary>A loaded save goes on: with several people still in it the saved-game screen asks who plays them (<paramref name="ask"/>).</summary>
    private void GoOn(LoadedSave loaded, bool ask, string note = "")
    {
        if (ask && SavedGameStart.AsksWhoPlays(loaded.Session.State))
        {
            ShowSavedGame(lan: null, loaded, note: note);
            return;
        }

        StartSaved(loaded, [], note);
    }

    /// <summary>
    /// The saved-game screen (ADR-196): a save and how each colour a person plays in it is played from now on: here, by the computer or, for a LAN
    /// host (<paramref name="lan"/>), by a LAN player. It shows <paramref name="loaded"/>, else loads the save picked. <paramref name="wire"/> joins a
    /// LAN host's lobby to the screen before the first save is shown; <paramref name="note"/> is shown with <paramref name="loaded"/>.
    /// </summary>
    private void ShowSavedGame(LanHosting? lan, LoadedSave? loaded, Action<SavedGameScreen>? wire = null, string note = "")
    {
        if (lan is null)
        {
            LeaveGame(); // the game being played ends here, as a load ends it
        }

        _menu.Close();
        Action back = lan is null ? ShowMainMenu : ShowMultiplayer;
        var screen = new SavedGameScreen { Lan = lan };
        ShowSetup(screen, back);
        screen.BackRequested += back;
        screen.Bind(SaveItems(GameSaves.List(SettledSaveFolder())), loaded?.Path);
        var shown = loaded;
        screen.SaveChosen += path =>
        {
            _autosaves.WaitForWrites();
            shown = GameSaves.TryLoad(path, GameContent.All, out var error);
            if (shown is null)
            {
                screen.ShowMessage($"Could not load: {error}");
                return;
            }

            screen.ShowGame(ViewOfSave(shown));
        };
        screen.StartRequested += seats =>
        {
            if (shown is not null)
            {
                StartSaved(shown, seats);
            }
        };
        wire?.Invoke(screen);
        if (loaded is not null)
        {
            screen.ShowGame(ViewOfSave(loaded));
            if (note.Length > 0)
            {
                screen.ShowMessage(note);
            }
        }
        else
        {
            screen.Choose();
        }
    }

    /// <summary>A loaded save as the saved-game screen shows it: the map and the save, the date and whose turn, the colours still in the game.</summary>
    private static SavedGameView ViewOfSave(LoadedSave saved)
    {
        var state = saved.Session.State;
        var lines = new List<string> { $"{state.Date}, {state.CurrentPlayer.Name}'s turn{(state.OpenBattles.Count == 0 ? "" : ", in a battle")}" };
        return new SavedGameView(
            $"{saved.Record.Map.Name}: '{saved.Record.Save?.Name ?? Path.GetFileName(saved.Path)}'",
            lines,
            [
                .. state.Players.Where(p => !p.IsDefeated).Select(p => new SavedSeat(
                    p.Id,
                    p.Name,
                    p.IsHuman,
                    $"{state.ObjectsOf<Core.Domain.Towns.Town>().Count(t => t.Owner == p.Id)} towns, {state.AllHeroesOf(p.Id).Count()} heroes")),
            ]);
    }

    /// <summary>
    /// Goes on with a loaded save: the colours <paramref name="seats"/> gives the computer are its from now on (a command, so the game's record keeps
    /// it); a LAN host's lobby hands its players to the game, in the colours of LAN players. <paramref name="note"/> goes before the status line's
    /// "Loaded".
    /// </summary>
    private void StartSaved(LoadedSave saved, IReadOnlyList<LanSeat> seats, string note = "")
    {
        var (path, session, record) = saved;
        var lobby = _lobby;
        _lobby = null;
        CloseSetup();
        _menu.Close();
        StopWatching();
        StopNetwork(keep: null, listening: lobby is not null);
        SavedGameStart.GoOn(session, seats.Where(s => s.Kind == LanSeatKind.Computer).Select(s => s.Id), lan: lobby is not null);

        _generated = record.Generated;
        _campaign = lobby is null ? ResumeCampaign(record.Campaign) : null; // a campaign map goes on with its campaign (ADR-241)
        HostLobbyGame(session, lobby);
        BeginGame(session, record.Map, resume: true);
        _status.Text = note.Length > 0 ? $"{note} {SaveSlotText.Loaded(path, record)}" : SaveSlotText.Loaded(path, record);
    }

    /// <summary>
    /// Puts the finished game into the ranking in the user data folder (ADR-101) under the names the winners typed; the table it went into, with
    /// its rows highlighted, or null when no row made it. A session is entered once.
    /// </summary>
    private RankingView? EnterRanking(IReadOnlyDictionary<PlayerId, string> names)
    {
        if (ReferenceEquals(_rankedSession, _session))
        {
            return null;
        }

        _rankedSession = _session;
        if (_session.FollowsHost)
        {
            return null; // the host's ranking has the game
        }

        var folder = ProjectSettings.GlobalizePath("user://");
        try
        {
            var record = GameReplay.Record(_initialMap, _session, generated: _generated);
            var places = RankingFile.AddGame(
                folder, record, _session.State, custom: !ShippedMaps.Contains(_initialMap.Name), DateTimeOffset.UtcNow,
                id => names.TryGetValue(id, out var name) ? name : _session.State.GetPlayer(id).Name);
            if (places.Count == 0)
            {
                return null;
            }

            var table = places[0].Table;
            var rows = RankingFile.Load(Path.Combine(folder, RankingFile.FileName))[table];
            return RankingViewOf(table, rows, places.Select(p => p.Row).ToHashSet());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _status.Text = $"Could not write the ranking: {e.Message}";
            return null;
        }
    }

    /// <summary>A ranking table as the victory screen and the leaderboard show it; <paramref name="highlight"/> are the rows to mark.</summary>
    private static RankingView RankingViewOf(RankingTable table, IReadOnlyList<RankingEntry> rows, IReadOnlySet<int> highlight) => new(
        RankingText.TableName(table),
        RankingText.Rows(rows, highlight)
            .Select(r => new RankingRowView(r.Rank, r.Player, r.Faction, r.Map, r.Difficulty, r.Days, r.Score, r.Title, r.Date, r.Highlight)).ToList());

    /// <summary>"Save replay" on the end screen (ADR-101): the game's record in <c>user://replays</c>.</summary>
    private string SaveReplay(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            name = $"{_initialMap.Name} day {_session.State.Date.AbsoluteDay}";
        }

        if (_client is { } client)
        {
            // A LAN client's replay is the host's record of the game (ADR-196).
            var folder = ProjectSettings.GlobalizePath(ReplaysFolder);
            client.RequestRecord(null, (record, error) =>
            {
                try
                {
                    _result.ShowMessage(record is null
                        ? $"Could not save the replay: {error}"
                        : $"Replay saved as {Path.GetFileName(GameSaves.SaveReplayRecord(folder, name, record))}.");
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    _result.ShowMessage($"Could not save the replay: {e.Message}");
                }
            });
            return "Asking the host for the game's record…";
        }

        try
        {
            var path = GameSaves.SaveReplay(ProjectSettings.GlobalizePath(ReplaysFolder), name, _initialMap, _session, _generated, _campaign?.Record);
            return $"Replay saved as {Path.GetFileName(path)}.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"Could not save the replay: {e.Message}";
        }
    }
}
