using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Achievements;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Network;
using EternalWars.Godot.Shared;
using EternalWars.Godot.Shared.Effects;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.Shared.Map;
using Godot;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Game;

/// <summary>
/// The game being played (ADR-452): starting a game, building its views on a session (the world, the HUD, the battle scene, the town scene and the
/// panels over them, by their composers) and leaving it; once a frame the <see cref="GameDirector"/> runs it (ADR-222); the turn shown, the
/// hot-seat hand-over screen (ADR-366), the autosave (ADR-058) and the result screen (ADR-057) with "Play again" (ADR-159).
/// </summary>
internal sealed class SessionComposer(
    GameParts parts,
    IGameFlow flow,
    WorldComposer world,
    HudComposer hud,
    BattleComposer battle,
    TownComposer town,
    SettingsComposer settings,
    SaveComposer saves,
    NetworkComposer network,
    ReplayComposer replays,
    CampaignComposer campaigns,
    AudioComposer audio)
{
    public void StartGame(GameState state)
    {
        ShowMap(state, resume: false);
        parts.Screens.Loading.Stage(Texts.Line("loading.kingdoms"), parts.Generated is null ? 0.18f : 0.5f);
        // The map as it is now is the start of the game: saves replay from it (ADR-058).
        var initial = MapConverter.ToDocument(state);
        var lobby = network.TakeLobby(); // a LAN host's lobby hands its players to the game
        parts.StopWatching();
        network.StopNetwork(keep: null, listening: lobby is not null);
        var session = new GameSession(state);
        network.HostLobbyGame(session, lobby); // before the map is shown: it is drawn for this computer's colours
        BeginGame(session, initial, resume: false);
    }

    private void ShowMap(GameState state, bool resume) =>
        parts.Screens.Loading.Begin(Texts.Shown(parts.Generated?.Template ?? state.Map.Name), $"{state.Map.Width} × {state.Map.Height}   ·   {ScoreRules.DifficultyOf(state).Name()}", resume: resume);

    /// <summary>
    /// Builds the world and the HUD for a session. A new game is started here; a loaded one (<paramref name="resume"/>)
    /// is already running, so the views are built from its state and a battle in progress is shown as it stands.
    /// </summary>
    public void BeginGame(GameSession session, MapDocument initialMap, bool resume)
    {
        ShowMap(session.State, resume);
        parts.Screens.Loading.Stage(Texts.Line("loading.landscape"), parts.Generated is null ? 0.32f : 0.56f);
        network.StopNetwork(keep: session); // a load or a replay leaves a LAN game
        parts.Autosaves.WaitForWrites(); // the game before's autosaves are on disk before this one's begin (ADR-532)
        if (parts.Game is { } previous)
        {
            Retire(previous);
        }

        var game = parts.Game = new Node3D { Name = "Game" };
        parts.Root.AddChild(game);

        parts.Screens.EnterGame();
        parts.Session = session;
        parts.InitialMap = initialMap;
        var playing = parts.Playing;

        // The computer players and the clock are a LAN host's; a client only shows them (ADR-198).
        // The views and handlers below hold this game's director, not the part: a callback after LeaveGame still finds it.
        var director = parts.Director = new GameDirector(
            session, parts.Host is { } host ? LanSeats.Of(host) : parts.Client is { } client ? LanSeats.Of(client) : null, watching: !playing);
        parts.Focus = new MapFocus(session, director, watching: parts.Watching);
        var autosave = parts.Autosave = new AutosaveSchedule(session, watching: !playing);
        parts.Menu.CanSave = playing; // a LAN client saves the host's record of the game (ADR-196)
        var state = session.State;

        var sun = world.Build(director);
        parts.Screens.Loading.Stage(Texts.Line("loading.heroes"), 0.66f);
        hud.BuildHud();
        network.BuildChat();
        battle.Build(director);
        parts.Battle.CameraEnvironment = AtmosphereView.BattleEnvironment(parts.Interface.Atmosphere, GraphicsLevel.Of(parts.Interface.Graphics)); // the spells' bloom (ADR-488)
        town.Build(sun);
        if (playing)
        {
            BuildResult(director);
            hud.BuildTimer();
            BuildHandOver(director);
            if (state.Options.PlayTest is { Cheats: true })
            {
                hud.BuildCheats(); // a play-test's cheats (ADR-267)
            }
        }
        else
        {
            parts.TimerPanel = null;
            parts.HandOver = null;
            replays.BuildBar(); // the viewer's controls; no ranking, end screen, clock or autosave (ADR-164)
        }

        hud.BuildCapture();
        settings.ApplySpeeds();
        FollowAutosave(game, session, autosave);
        FollowSimultaneousDays(game, session);
        FollowTurns(game, session, director, playing);
        world.Follow();
        audio.Follow(); // the game's sounds and music (ADR-486)
        parts.Screens.Loading.Stage(Texts.Line("loading.light"), 0.86f);
        WarmUpShaders(game, sun);

        if (resume)
        {
            if (playing && !director.Resumed())
            {
                OpenHandOver(director);
            }

            var player = parts.Context.Viewer ?? state.CurrentPlayer.Id;
            parts.MapInput.Select(parts.MapInput.PlannedHero(player) ?? parts.Focus.FirstHeroOf(player), focus: true);
            parts.Battle.Restore();
            if (playing)
            {
                ShowResult();
            }
        }
        else
        {
            parts.Session.Start();
            if (autosave.Started())
            {
                saves.Autosave();
            }
        }

        if (playing && parts.Context.Viewer is { } viewer && parts.Focus.FirstHeroOf(viewer) is { } first)
        {
            parts.Hud.HeroScreen.Prepare(first);
        }

        if (playing && parts.Host is null && parts.Client is null && parts.Hud.TownScreen.Scene is { KeptLayouts: > 1 })
        {
            parts.World.PrepareViewers(state.Players.Where(p => !p.IsDefeated && director.PlaysHere(p.Id)).Select(p => p.Id));
        }

        if (playing && parts.Context.Viewer is { } current)
        {
            world.PrepareNext(current);
        }

        parts.Screens.Loading.Finish();
    }

    /// <summary>Autosave once the command that began a turn is logged and settled (ADR-058).</summary>
    private void FollowAutosave(Node game, GameSession session, AutosaveSchedule autosave)
    {
        game.SubscribeWhileInTree<TurnStarted>(session.Events, _ => autosave.TurnStarted());
        game.SubscribeWhileInTree<CommandExecuted>(session.Events, _ =>
        {
            if (autosave.CommandExecuted())
            {
                saves.Autosave();
            }
        });
    }

    /// <summary>The simultaneous first week of a LAN game (ADR-197): the status line says how today is played.</summary>
    private void FollowSimultaneousDays(Node game, GameSession session)
    {
        game.SubscribeWhileInTree<SimultaneousDayStarted>(session.Events, e =>
            parts.Tell(Texts.Line(parts.Session.State.Players.Any(p => !p.IsHuman && !p.IsDefeated)
                ? Texts.Key("game.session.day-at-once-computers") : Texts.Key("game.session.day-at-once"), ("day", e.Date.AbsoluteDay))));
        game.SubscribeWhileInTree<SimultaneousDaysEnded>(session.Events, e => parts.Tell(Texts.Line("game.session.turn-by-turn", ("reason", e.Reason))));
    }

    /// <summary>
    /// A turn started: the HUD's screens close and the map turns to it. The map stays with the last human here, who watches the computer heroes it
    /// can see (ADR-090), or another computer's player; while the computer's moves are shown, the turn waits for them. The viewer keeps its own eyes
    /// on the map (ADR-164).
    /// </summary>
    private void FollowTurns(Node game, GameSession session, GameDirector director, bool playing)
    {
        game.SubscribeWhileInTree<TurnStarted>(session.Events, e =>
        {
            parts.Hud.CloseScreens(); // the turn may have ended on the timer with a screen open
            parts.Focus.TurnStarted();
            if (!playing)
            {
                replays.TurnStarted();
                return;
            }

            if (director.TurnStarted(e.Player, parts.ShowingComputerMoves))
            {
                world.ShowTurn(e.Player);
            }
            else
            {
                OpenHandOver(director); // a hot-seat tournament's turn waits for its person to take the screen
            }
        });
    }

    /// <summary>Takes the game being played down: its world, HUD and screens. Nothing runs until a new game or a load builds them again.</summary>
    public void LeaveGame()
    {
        network.StopNetwork(keep: null);
        parts.Menu.Close();
        parts.Menu.CanSave = false;
        parts.StopWatching();
        if (parts.Game is null)
        {
            return;
        }

        Retire(parts.Game);
        parts.Game = null;
        parts.Screens.LeaveGame();
        parts.Context = null!;
        parts.Status = null!;
        parts.Director = null;
        parts.Focus = null!;
        parts.Autosave = null;
        parts.TimerPanel = null;
        parts.HandOver = null;
        parts.AutoCombat = null;
        parts.Chat = null;
        parts.Pause = null;
        parts.Session = null!;
        parts.InitialMap = null!;
        parts.World = null!;
        parts.Camera = null!;
        parts.Atmosphere = null!;
        parts.Hud = null!;
        parts.MapInput = null!;
        parts.Battle = null!;
        parts.BattleHud = null!;
        parts.BattleInput = null;
        parts.Result = null!;
        parts.Cheats = null;
    }

    private void Retire(Node game)
    {
        var tree = game.GetTree();
        game.ProcessMode = Node.ProcessModeEnum.Disabled;
        parts.Battle.ReleaseResources();
        parts.World.ReleaseResources();
        // An input handler can queue deletion before this frame's ProcessFrame signal.
        // Start collecting only after the retired views have actually left the tree.
        game.TreeExited += () => tree.ProcessFrame += Collect;
        game.QueueFree();

        void Collect()
        {
            tree.ProcessFrame -= Collect;
            EngineExit.CollectResources();
            // The engine processes native frees between frames. Their dependencies
            // can still have managed wrappers during the first collection.
            tree.ProcessFrame += CollectDependencies;
        }

        void CollectDependencies()
        {
            tree.ProcessFrame -= CollectDependencies;
            EngineExit.CollectResources();
        }
    }

    /// <summary>
    /// Once a frame the <see cref="GameDirector"/> runs the game (ADR-222): the turn timer's clock (ADR-091), the turn the map waits to turn to,
    /// then the computer players' turns, one a frame (ADR-059). The screens open here (the menu, the battle scene, the auto combat question) hold
    /// the AI and the end of a turn played here; while computer heroes' moves are being shown (ADR-090), the AI, the clock and the next human
    /// turn wait for them.
    /// </summary>
    public void Process(double delta)
    {
        if (parts.Director is not { } director)
        {
            return;
        }

        var showing = parts.ShowingComputerMoves;
        if (director.RunClock(delta, showing, parts.Screens.HoldTheGame) is { } clock && parts.TimerPanel is { } timer)
        {
            if (clock.Warning is { } warning)
            {
                timer.Warn(warning);
            }

            timer.ShowTime(clock.SecondsLeft, clock.Stopped, clock.Up, delta);
        }

        if (showing)
        {
            return;
        }

        if (director.TakeTurnToShow() is { } player)
        {
            world.ShowTurn(player);
        }

        OpenHandOver(director); // a turn that waited for the computer's moves may wait for its person now

        director.PlayComputer(parts.Screens.HoldTheGame);
    }

    /// <summary>
    /// The hot-seat hand-over screen of a tournament (ADR-366) over the map, the HUD and the turn timer: the turn waiting behind it is shown once its
    /// person takes the screen.
    /// </summary>
    private void BuildHandOver(GameDirector director)
    {
        var layer = new CanvasLayer { Name = "HandOver", Layer = 5 };
        parts.Game!.AddChild(layer);
        var handOver = parts.HandOver = new HandOverPanel();
        layer.AddChild(handOver);
        handOver.Bind(parts.Session);
        handOver.Taken += () =>
        {
            if (director.TakeHandOver() is { } player)
            {
                world.ShowTurn(player);
            }
        };
    }

    /// <summary>Covers the window while a person's turn waits for them to take the screen (<see cref="GameDirector.HandOver"/>).</summary>
    private void OpenHandOver(GameDirector director)
    {
        if (director.HandOver is { } player && parts.HandOver is { IsOpen: false } handOver)
        {
            parts.Info.Close();
            handOver.Open(player);
        }
    }

    /// <summary>
    /// The result screen of a won or lost game (ADR-057). A battle that decided the game is shown to its end first.
    /// </summary>
    private void BuildResult(GameDirector director)
    {
        var layer = new CanvasLayer { Name = "Result", Layer = 3 };
        parts.Game!.AddChild(layer);
        var result = parts.Result = new GameResultPanel();
        layer.AddChild(result);
        result.Bind(saves.EnterRanking, saves.SaveReplay);
        // The viewer exits to the menu. Preserve the campaign's pending next map and any live LAN seats.
        if (parts.Client is null && parts.Host is null && parts.Campaign is null)
        {
            result.WatchRequested += replays.WatchFinished;
        }
        result.MainMenuRequested += flow.ShowMainMenu;
        result.PlayAgainRequested += PlayAgain;
        result.CampaignContinueRequested += campaigns.ContinueCampaign;
        result.CampaignRetryRequested += () => campaigns.ShowCampaignIntro();
        result.CanPlayAgain = parts.Client is null; // a LAN client's rematch is the host's to start (ADR-199)
        result.PlaysHere = director.PlaysHere;

        parts.Hud.ReportGameFlow(); // the arena's day 2, defeats, a lost last town
        parts.Game.SubscribeWhileInTree<GameEnded>(parts.Session.Events, _ => parts.Context.AfterPlayback(() =>
        {
            // Once the hero has walked to what ended the game (ADR-754); a battle's own result comes first, and closing it shows this one.
            if (!parts.Battle.IsOpen && !result.Visible)
            {
                ShowResult();
            }
        }));
        parts.Battle.Closed += () =>
        {
            if (parts.Session.State.Outcome is not null)
            {
                ShowResult();
            }
        };
    }

    private void ShowResult()
    {
        if (parts.Session.State.Outcome is { } outcome)
        {
            parts.Result.Campaign = campaigns.CampaignResultOf(parts.Session.State);
            parts.Result.ShowOutcome(parts.Session.State, outcome);
            if (parts.Playing)
            {
                parts.Result.ShowAchievements(CountTheGame(parts.Session.State, parts.Result.PlaysHere, parts.RecordsPath));
            }
        }
    }

    /// <summary>
    /// The shader warm-up (ADR-494): once the world's views have built their pieces, every way the world, the battle scene and the effects are
    /// drawn is drawn once out of sight, so the first sight of water, a glow or a spell does not stutter. <c>--no-warmup</c> skips it,
    /// <c>--pipelines</c> logs it and every pipeline compiled while drawing after it.
    /// </summary>
    private void WarmUpShaders(Node game, DirectionalLight3D sun)
    {
        if (LaunchArguments.Pipelines)
        {
            game.AddChild(new PipelineWatch { Name = "PipelineWatch" });
        }

        if (LaunchArguments.NoWarmup)
        {
            return;
        }

        var warmup = ShaderWarmup.Start(game, [game], sun, parts.Atmosphere.Environment, ShaderWarmup.Effects);
        if (LaunchArguments.Pipelines)
        {
            warmup.Finished += (copies, compiled) => GD.Print($"pipelines: the warm-up drew {copies} copies; compiled {compiled}");
        }
    }

    /// <summary>
    /// Counts a finished game into the person's lifetime statistics and achievements (ADR-491) in the records file at <paramref name="path"/>
    /// (<see cref="GameParts.RecordsPath"/>), once per game (a
    /// reload of the ended game counts nothing new), and returns the achievements it earned. The person is the human at this computer who won,
    /// else the first one; a game with none counts nothing.
    /// </summary>
    private static IReadOnlyList<Achievement> CountTheGame(GameState state, Func<PlayerId, bool>? playsHere, string path)
    {
        var here = state.Players.Where(p => p.IsHuman && (playsHere?.Invoke(p.Id) ?? true)).ToList();
        if ((here.FirstOrDefault(p => state.Outcome?.Won(p.Id) == true) ?? here.FirstOrDefault()) is not { } person)
        {
            return [];
        }

        try
        {
            var key = $"{state.Options.Seed}|{state.Map.Name}|{person.Id.Value}";
            if (ProfileRecordsFile.LoadToUpdate(path) is not { } records || records.HasCounted(key)) // a file that cannot be read now is left alone
            {
                return [];
            }

            var (counted, earned) = records.With(FinishedGame.Of(state, person.Id), key, DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            ProfileRecordsFile.Save(path, counted);
            return earned;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"The records could not be kept: {e.Message}");
            return [];
        }
    }

    /// <summary>
    /// "Play again" on an arena's or a tournament's result screen (ADR-159, ADR-366): the game's start map with the same players, teams, factions and
    /// options (a tournament's length too), and a new seed, so the luck of the rematch is its own. A LAN host's rematch keeps its players: each
    /// client gets the new game (ADR-199).
    /// </summary>
    private void PlayAgain()
    {
        var seed = (ulong)System.Random.Shared.NextInt64(); // a new game's seed, as the new-game screen draws one
        var initialMap = parts.InitialMap;
        var state = GameRematch.State(initialMap, parts.Session.State, GameContent.All, seed, keepControllers: parts.Host is not null);
        if (parts.Host is { } host)
        {
            var session = new GameSession(state);
            session.Start();
            if (host.PlayAgain(session) is { IsAccepted: false, Error: var error })
            {
                parts.Status.Text = error ?? "";
                return;
            }

            BeginGame(session, initialMap, resume: true);
        }
        else
        {
            StartGame(state);
        }

        parts.Status.Text = Texts.Line("game.session.new-game", ("map", parts.InitialMap.Name), ("seed", seed));
    }
}
