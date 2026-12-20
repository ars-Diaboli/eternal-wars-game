using EternalWars.Core.Data.Records;
using EternalWars.Core.Data.Settings;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Godot.Shared;
using EternalWars.Godot.UI;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Setup;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The game app's files (ADR-452): the F10 menu's save and load (ADR-058) with F5 quick save and F9 quick load, the autosave slots, the main menu's
/// Continue (ADR-232), and the ranking and replay of a finished game (ADR-101). A save with several people's colours asks who plays them from now
/// on; a LAN client saves the host's record of the game (ADR-196). Selection rows preview header metadata and protect autosave slots (ADR-679).
/// </summary>
internal sealed class SaveComposer(GameParts parts, IGameFlow flow, NetworkComposer network)
{
    public const string SavesFolder = "user://saves";

    public const string ReplaysFolder = "user://replays";

    /// <summary>The maps that ship with the game (by name); every other hand-made map is "custom" in the ranking (ADR-101).</summary>
    private static readonly HashSet<string> ShippedMaps = [DemoScenario.Name, TownsScenario.Name, EmberMarchScenario.Name, .. ArenaScenarios.All.Select(a => a.Name)];

    /// <summary>The session last put into the ranking, so a game is entered once.</summary>
    private GameSession? _rankedSession;

    /// <summary>
    /// The start of a turn goes into the two autosave slots, this turn's and the previous turn's, when <see cref="AutosaveSchedule"/> says. Only
    /// the snapshot is taken here, on the game's thread; it is serialized and written on a task (ADR-532), and a write that failed is said once a
    /// frame (<see cref="ReportAutosaveFailures"/>).
    /// </summary>
    public void Autosave() => parts.Autosaves.Write(parts.SaveFolder, AutosaveSnapshot.Take(parts.InitialMap, parts.Session, parts.Generated, parts.Campaign?.Record));

    /// <summary>Once a frame: an autosave whose file could not be written is said on the status line, as when it was written in the frame.</summary>
    public void ReportAutosaveFailures()
    {
        while (parts.Autosaves.TryTakeFailure(out var failure))
        {
            if (failure is not (IOException or UnauthorizedAccessException))
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failure);
            }

            if (GodotObject.IsInstanceValid(parts.Status))
            {
                parts.Status.Text = Texts.Line("save.autosave.error", ("error", failure.Message));
            }
        }
    }

    /// <summary>The F10 menu's saves, loads, main menu and auto combat setting (ADR-090); it works on the adventure map and in battle.</summary>
    public void BindMenu()
    {
        parts.Menu.Bind(() => SaveItems(GameSaves.List(parts.SettledSaveFolder())), path =>
        {
            parts.Autosaves.WaitForWrites();
            GameSaves.Delete(path);
        });
        parts.Menu.SaveRequested += name =>
        {
            var path = GameSaves.PathFor(parts.SaveFolder, name);
            if (File.Exists(path))
            {
                var existing = SaveItems(GameSaves.List(parts.SettledSaveFolder()))
                    .FirstOrDefault(item => Path.GetFileName(item.Path).Equals(Path.GetFileName(path), StringComparison.OrdinalIgnoreCase));
                ConfirmDialog.Open(parts.Menu, Texts.Key("game-menu.save"),
                    existing is null
                        ? ConfirmDialog.Lines(Texts.Line("save.overwrite", ("name", name)))
                        : ConfirmDialog.Lines(Texts.Line("save.overwrite", ("name", name)), existing.Preview),
                    Texts.Key("save.replace"), () =>
                    {
                        Save(name);
                        parts.Menu.SavesChanged();
                    }, cancelFirst: true);
                return;
            }

            Save(name);
        };
        parts.Menu.LoadRequested += Load;
        parts.Menu.MainMenuRequested += flow.ShowMainMenu;
        parts.Menu.Opened += () => parts.Menu.ShowAutoCombat(
            AutoCombatSettingPlayer() is { } player ? parts.Session.State.GetPlayer(player).Name : null,
            AutoCombatSettingPlayer() is { } shown ? (int)parts.Session.State.GetPlayer(shown).AutoCombat : 0);
        parts.Menu.AutoCombatSelected += mode =>
        {
            // The setting it has already is no command (the rules refuse it, ADR-525).
            if (AutoCombatSettingPlayer() is { } player && parts.Session.State.GetPlayer(player).AutoCombat != (AutoCombatMode)mode)
            {
                var result = parts.Session.Execute(new SetAutoCombatCommand(player, (AutoCombatMode)mode));
                parts.Menu.SetMessage(result.IsAccepted ? Texts.Line("save.auto", ("mode", (AutoCombatMode)mode)) : Texts.Line("save.refused", ("reason", result.Error)));
            }
        };
    }

    /// <summary>The save menu's and the replay list's lines for a folder's files.</summary>
    public static List<SaveItem> SaveItems(IReadOnlyList<SaveEntry> entries)
    {
        var lines = SaveSlotText.Lines(entries);
        return lines.Select((line, index) =>
        {
            var entry = entries[index];
            var compatibility = Compatibility(line.FormatVersion);
            var preview = entry.Info is { } info
                ? Texts.Line("save.preview.detail",
                    ("map", info.Map),
                    ("player", string.IsNullOrWhiteSpace(info.Player) ? Texts.Line("save.preview.unknown") : info.Player),
                    ("day", string.IsNullOrWhiteSpace(info.Date) ? Texts.Line("save.preview.unknown") : info.Date),
                    ("time", SaveSlotText.LocalTime(info.SavedAt)),
                    ("compatibility", compatibility)) + "\n" + Texts.Line("save.preview.header-only")
                : Texts.Line("save.preview.unreadable", ("error", entry.Error ?? Texts.Line("save.preview.unknown")));
            return new SaveItem(line.Path, $"{line.Label}   {compatibility}", line.Name, line.Loadable, preview, line.Deletable);
        }).ToList();
    }

    private static string Compatibility(int? version) => version switch
    {
        null => Texts.Line("save.compatibility.unknown"),
        > GameRecordDocument.CurrentFormatVersion => Texts.Line("save.compatibility.newer", ("version", version.Value)),
        < GameRecordDocument.CurrentFormatVersion => Texts.Line("save.compatibility.legacy", ("version", version.Value)),
        _ => Texts.Line("save.compatibility.current", ("version", version.Value)),
    };

    /// <summary>
    /// Whose auto combat setting the menu shows (ADR-090): the human in the battle against the computer, else the current player if human; null
    /// before a game or on a computer's turn.
    /// </summary>
    private PlayerId? AutoCombatSettingPlayer() =>
        parts.Context is null || !parts.Playing ? null
        : parts.Session.Queries.AutoCombatPlayer() ?? (parts.Session.State.CurrentPlayer.IsHuman ? parts.Session.State.CurrentPlayer.Id : null);

    /// <summary>F9: the quick save loads as it was saved (everyone plays here), when there is one.</summary>
    public void QuickLoad()
    {
        if (File.Exists(GameSaves.PathFor(parts.SettledSaveFolder(), GameSaves.QuickSaveName)))
        {
            void Resume() => Load(GameSaves.PathFor(parts.SaveFolder, GameSaves.QuickSaveName), ask: false);
            if (parts.Host is not null || parts.Client is not null)
            {
                ConfirmDialog.Open(parts.Menu, Texts.Key("lan.quick-load"), ConfirmDialog.Lines(Texts.Key("lan.leave")),
                    Texts.Key("lan.quick-load"), Resume, cancelFirst: true);
                return;
            }

            Resume();
        }
        else
        {
            parts.Status?.SetText(Texts.Line("save.none"));
        }
    }

    public void Save(string name)
    {
        if (parts.Client is { } client)
        {
            // A LAN client's save is the host's whole record of the game (ADR-196), which loads on one computer.
            parts.Menu.SetMessage(Texts.Line("save.ask"));
            client.RequestRecord(name.Trim(), (record, error) =>
            {
                try
                {
                    Report(record is null ? Texts.Line("save.failed", ("error", error)) : Texts.Line("save.saved", ("name", Path.GetFileName(GameSaves.SaveRecord(parts.SaveFolder, name, record))[..^GameRecordSerializer.SaveExtension.Length])));
                    parts.Menu.SavesChanged();
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    Report(Texts.Line("save.failed", ("error", e.Message)));
                }
            });
            return;
        }

        try
        {
            GameSaves.Save(parts.SaveFolder, name, parts.InitialMap, parts.Session, parts.Generated, parts.Campaign?.Record);
            parts.Menu.SetMessage(Texts.Line("save.saved", ("name", name)));
            parts.Status.Text = Texts.Line("save.saved", ("name", name));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            parts.Menu.SetMessage(Texts.Line("save.failed", ("error", e.Message)));
        }
    }

    /// <summary>
    /// The save menu's message and the status line, for an answer that comes later (a LAN client's save) or one given with the menu closed (F9's
    /// quick load).
    /// </summary>
    private void Report(string text)
    {
        parts.Menu.SetMessage(text);
        parts.Tell(text);
    }

    public void Load(string path) => Load(path, ask: true);

    /// <summary>
    /// Loads a save. One with several people's colours still in the game asks who plays them from now on (<paramref name="ask"/>, ADR-196; F9's
    /// quick load does not: everyone plays here, as saved); one with a single person goes on at once.
    /// </summary>
    private void Load(string path, bool ask)
    {
        parts.Screens.Loading.Begin(Texts.Line("loading.saved"), resume: true);
        parts.Screens.Loading.Stage(Texts.Line("loading.save"), 0.08f);
        parts.Autosaves.WaitForWrites();
        if (GameSaves.TryLoad(path, GameContent.All, out var error) is not { } loaded)
        {
            parts.Screens.Loading.Clear();
            Report(Texts.Line("save.load.error", ("error", error)));
            return;
        }

        GoOn(loaded, ask);
    }

    /// <summary>
    /// The main menu's Continue: the newest save that loads (ADR-232). The newer ones that did not are named on the status line or the saved-game
    /// screen; when none loads, the save menu opens and says why.
    /// </summary>
    public void Continue()
    {
        parts.Screens.Loading.Begin(Texts.Line("menu.continue"), resume: true);
        parts.Screens.Loading.Stage(Texts.Line("loading.latest"), 0.08f);
        if (GameSaves.LoadNewest(GameSaves.List(parts.SettledSaveFolder()), GameContent.All, out var skipped) is not { } loaded)
        {
            parts.Screens.Loading.Clear();
            parts.Menu.Open();
            parts.Menu.SetMessage(Texts.Line("save.load.error", ("error", SaveSlotText.Skipped(skipped))));
            return;
        }

        GoOn(loaded, ask: true, SaveSlotText.Skipped(skipped));
    }

    /// <summary>A loaded save goes on: with several people still in it the saved-game screen asks who plays them (<paramref name="ask"/>).</summary>
    private void GoOn(LoadedSave loaded, bool ask, string note = "")
    {
        if (ask && SavedGameStart.AsksWhoPlays(loaded.Session.State))
        {
            parts.Screens.Loading.Clear();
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
    public void ShowSavedGame(LanHosting? lan, LoadedSave? loaded, Action<SavedGameScreen>? wire = null, string note = "")
    {
        if (lan is null)
        {
            flow.LeaveGame(); // the game being played ends here, as a load ends it
        }

        parts.Menu.Close();
        Action back = lan is null ? flow.ShowMainMenu : flow.ShowMultiplayer;
        var screen = new SavedGameScreen { Lan = lan };
        parts.Screens.ShowSetup(screen, back);
        screen.BackRequested += back;
        screen.Bind(SaveItems(GameSaves.List(parts.SettledSaveFolder())), loaded?.Path);
        var shown = loaded;
        screen.SaveChosen += path =>
        {
            parts.Autosaves.WaitForWrites();
            parts.Screens.Loading.Begin(Texts.Line("loading.saved"), resume: true);
            parts.Screens.Loading.Stage(Texts.Line("loading.save"), 0.08f);
            shown = GameSaves.TryLoad(path, GameContent.All, out var error);
            parts.Screens.Loading.Clear();
            if (shown is null)
            {
                screen.ShowMessage(Texts.Line("save.load.error", ("error", error)));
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
        var turn = state.OpenBattles.Count == 0
            ? Texts.Line("save.turn", ("date", state.Date), ("player", state.CurrentPlayer.Name))
            : Texts.Line("save.battle", ("date", state.Date), ("player", state.CurrentPlayer.Name));
        var lines = new List<string> { turn };
        return new SavedGameView(
            Texts.Line("save.title", ("map", saved.Record.Map.Name), ("name", saved.Record.Save?.Name ?? Path.GetFileName(saved.Path))),
            lines,
            [
                .. state.Players.Where(p => !p.IsDefeated).Select(p => new SavedSeat(
                    p.Id,
                    p.Name,
                    p.IsHuman,
                    Texts.Line("save.forces", ("towns", state.ObjectsOf<Core.Domain.Towns.Town>().Count(t => t.Owner == p.Id)), ("heroes", state.AllHeroesOf(p.Id).Count())))),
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
        var lobby = network.TakeLobby();
        parts.Screens.CloseSetup();
        parts.Menu.Close();
        parts.StopWatching();
        network.StopNetwork(keep: null, listening: lobby is not null);
        SavedGameStart.GoOn(session, seats.Where(s => s.Kind == LanSeatKind.Computer).Select(s => s.Id), lan: lobby is not null);

        parts.Generated = record.Generated;
        parts.Campaign = lobby is null ? CampaignComposer.ResumeCampaign(record.Campaign, record.Map.Name) : null; // a campaign map goes on with its campaign (ADR-241)
        network.HostLobbyGame(session, lobby);
        flow.BeginGame(session, record.Map, resume: true);
        parts.Status.Text = note.Length > 0 ? $"{note} {SaveSlotText.Loaded(path, record)}" : SaveSlotText.Loaded(path, record);
    }

    /// <summary>
    /// Puts the finished game into the ranking in the user data folder (ADR-101) under the names the winners typed; the table it went into, with
    /// its rows highlighted, or null when no row made it. A session is entered once.
    /// </summary>
    public RankingView? EnterRanking(IReadOnlyDictionary<PlayerId, string> names)
    {
        if (ReferenceEquals(_rankedSession, parts.Session))
        {
            return null;
        }

        _rankedSession = parts.Session;
        if (parts.Session.FollowsHost)
        {
            return null; // the host's ranking has the game
        }

        var folder = ProjectSettings.GlobalizePath("user://");
        try
        {
            var record = GameReplay.Record(parts.InitialMap, parts.Session, generated: parts.Generated);
            var places = RankingFile.AddGame(
                folder, record, parts.Session.State, custom: !ShippedMaps.Contains(parts.InitialMap.Name), DateTimeOffset.UtcNow,
                id => names.TryGetValue(id, out var name) ? name : parts.Session.State.GetPlayer(id).Name);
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
            parts.Status.Text = Texts.Line("save.ranking.error", ("error", e.Message));
            return null;
        }
    }

    /// <summary>A ranking table as the victory screen and the leaderboard show it; <paramref name="highlight"/> are the rows to mark.</summary>
    public static RankingView RankingViewOf(RankingTable table, IReadOnlyList<RankingEntry> rows, IReadOnlySet<int> highlight) => new(
        RankingText.TableName(table),
        RankingText.Rows(rows, highlight)
            .Select(r => new RankingRowView(r.Rank, r.Player, r.Faction, r.Map, r.Difficulty, r.Days, r.Score, r.Title, r.Date, r.Highlight)).ToList());

    /// <summary>"Save replay" on the end screen (ADR-101): the game's record in <c>user://replays</c>.</summary>
    public string SaveReplay(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            name = $"{parts.InitialMap.Name} day {parts.Session.State.Date.AbsoluteDay}";
        }

        if (parts.Client is { } client)
        {
            // A LAN client's replay is the host's record of the game (ADR-196).
            var folder = ProjectSettings.GlobalizePath(ReplaysFolder);
            client.RequestRecord(null, (record, error) =>
            {
                try
                {
                    parts.Result.ShowMessage(record is null
                        ? Texts.Line("save.replay.error", ("error", error))
                        : Texts.Line("save.replay", ("file", Path.GetFileName(GameSaves.SaveReplayRecord(folder, name, record)))));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    parts.Result.ShowMessage(Texts.Line("save.replay.error", ("error", e.Message)));
                }
            });
            return Texts.Line("save.record");
        }

        try
        {
            var path = GameSaves.SaveReplay(ProjectSettings.GlobalizePath(ReplaysFolder), name, parts.InitialMap, parts.Session, parts.Generated, parts.Campaign?.Record);
            return Texts.Line("save.replay", ("file", Path.GetFileName(path)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Texts.Line("save.replay.error", ("error", e.Message));
        }
    }
}
