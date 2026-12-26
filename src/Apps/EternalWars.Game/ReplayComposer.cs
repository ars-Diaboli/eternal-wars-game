using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Setup;
using Godot;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Game;

/// <summary>
/// The replay viewer (ADR-101, ADR-164, ADR-452): the Replays and Saves tabs, then a <see cref="ReplayController"/> (ADR-222) wired to the same
/// world, HUD and battle views as a game, watch-only, with <see cref="ReplayControlBar"/> along the bottom. Each frame, once the heroes' steps and
/// the battle's animations have played, the controller runs the next command; a finished battle's result stays a moment. Jumps (next turn, next
/// day, a day) rebuild the views on a session put at that point. "Play from here" plays a battle on by hand (one only the computer fought from
/// its start, ADR-233) and comes back, or on the map leaves the viewer for a game of the player's own from that point.
/// </summary>
internal sealed class ReplayComposer(GameParts parts, IGameFlow flow, SettingsComposer settings)
{
    private const string ReplaysFolder = SaveComposer.ReplaysFolder;

    public void ShowReplays()
    {
        var screen = new ReplayListScreen();
        parts.Screens.ShowSetup(screen, back: flow.ShowMainMenu);
        screen.Bind(
            SaveComposer.SaveItems(GameSaves.ListReplays(ProjectSettings.GlobalizePath(ReplaysFolder))), SaveComposer.SaveItems(GameSaves.List(parts.SettledSaveFolder())));
        screen.BackRequested += flow.ShowMainMenu;
        screen.WatchRequested += path => Watch(path, screen.SetMessage);
        screen.DeleteRequested += item => DeleteReplay(screen, item);
    }

    private static void DeleteReplay(ReplayListScreen screen, SaveItem item)
    {
        try
        {
            GameSaves.Delete(item.Path);
            screen.RemoveDeleted(item.Path);
            screen.SetMessage(Texts.Key("game-menu.deleted"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            screen.SetMessage(Texts.Line("game-menu.delete-failed", ("reason", e.Message)));
        }
    }

    /// <summary>Opens a replay or a save in the viewer, playing from day 1; a record that does not replay stays on the list with the reason.</summary>
    public void Watch(string path, Action<string>? report) => Watch(() => GameRecordSerializer.Load(path), report);

    /// <summary>Local results can open the finished session without creating or replacing a replay file (ADR-681).</summary>
    public void WatchFinished() => Watch(
        () => GameReplay.Record(parts.InitialMap, parts.Session, generated: parts.Generated, campaign: parts.Campaign?.Record),
        parts.Result.ShowMessage);

    private void Watch(Func<GameRecordDocument> read, Action<string>? report)
    {
        GameRecordDocument record;
        ReplayPlayer player;
        try
        {
            parts.Screens.Loading.Begin(Texts.Line("loading.replay"), resume: true);
            parts.Screens.Loading.Stage(Texts.Line("loading.record"), 0.08f);
            record = read();
            player = ReplayPlayer.Open(record, GameContent.All);
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException or System.Text.Json.JsonException or NotSupportedException or IOException
                                      or UnauthorizedAccessException or KeyNotFoundException)
        {
            parts.Screens.Loading.Clear();
            var message = Texts.Line("replay.unavailable", ("error", e.Message));
            if (report is null)
            {
                GD.PushError(message); // --replay= from the command line
            }
            else
            {
                report(message);
            }

            return;
        }

        parts.Screens.CloseSetup();
        parts.Replay = new ReplayController(player, parts.ReplaySpeed);
        parts.Generated = record.Generated;
        parts.Campaign = null; // the viewer only watches
        flow.BeginGame(player.Session, record.Map, resume: true);
    }

    /// <summary>The viewer's controls along the bottom of the game being begun (no ranking, end screen, clock or autosave).</summary>
    public void BuildBar()
    {
        var replay = parts.Replay!;
        var layer = new CanvasLayer { Name = "ReplayBar", Layer = 4 };
        parts.Game!.AddChild(layer);
        var bar = parts.ReplayBar = new ReplayControlBar();
        layer.AddChild(bar);
        bar.Bind(parts.Session.State.Players.Select(p => p.Name).ToList(), parts.ReplaySpeed, replay.ViewerIndex);
        bar.TakingOver = replay.IsTakingOver;
        bar.PlayToggled += replay.Toggle;
        bar.SpeedChanged += speed =>
        {
            (parts.ReplaySpeed, replay.Speed) = (speed, speed);
            settings.ApplySpeeds();
        };
        bar.StepRequested += delta => SeekReplay(Math.Clamp(replay.Player.Position + delta, 0, replay.Player.Count));
        bar.NextTurnRequested += () => SeekReplay(replay.Player.NextTurnPosition());
        bar.NextDayRequested += () => SeekReplay(replay.Player.NextDayPosition());
        bar.DayRequested += day => SeekReplay(replay.Player.DayPosition(day));
        bar.ViewerChanged += index =>
        {
            replay.ViewerIndex = index;
            parts.Context.SetViewer(replay.Viewer(parts.Session.State));
        };
        bar.SkipRequested += SkipBattle;
        bar.TakeOverRequested += TakeOver;
        bar.LeaveRequested += flow.ShowMainMenu;
        bar.BackRequested += BackToReplay;
        if (replay.IsTakingOver)
        {
            parts.Battle.Closed += BackToReplay; // the battle is over and its result seen
            bar.SetStatus(replay.TakeOverStatus);
        }
        else
        {
            // On a simultaneous day the replay shows one battle at a time (ADR-366): another person's, fought meanwhile, is shown from where it is.
            parts.Battle.Closed += () => parts.Battle.Restore();
        }
    }

    /// <summary>A turn started in the replay: a short pause before its first command.</summary>
    public void TurnStarted() => parts.Replay?.TurnStarted();

    /// <summary>
    /// One frame of the viewer: the bar shows where the replay is; while playing, the controller runs the next command once the views have
    /// caught up (heroes' steps, the battle's animations, a finished battle's result for a moment). A hero's next step runs a frame before its last
    /// one ends, so a walk recorded step by step (ADR-761) goes on without a pause.
    /// </summary>
    public void Process(double delta)
    {
        if (!parts.Watching || parts.Replay is not { } replay || parts.Context is null)
        {
            return;
        }

        ShowReplayState();
        var battle = parts.Battle;
        var frame = replay.Advance(
            delta,
            new ReplayViews(parts.Menu.Visible, parts.Context.Now + delta < parts.Context.PlaybackEnd, battle.IsBusy, battle.IsOpen && battle.Result is not null));
        switch (frame.Kind)
        {
            case ReplayAdvance.LeaveResult:
                parts.BattleHud.Continue();
                break;
            case ReplayAdvance.Diverged:
                // The controller has put the record's game back where it was, paused: the views are built again on it.
                GD.PushWarning($"Replay viewer: {frame.Problem}");
                flow.BeginGame(replay.Player.Session, replay.Player.Record.Map, resume: true);
                break;
        }
    }

    /// <summary>
    /// The viewer's input: Space plays or pauses, Enter or Escape leaves a battle's result, L switches the level, a right click opens the
    /// information window (through the eyes shown, or the current player's on the whole map); nothing issues a command. While a battle is played
    /// on, the battle's own input works and the map's does not. True when the event is the viewer's (the game's input then does nothing).
    /// </summary>
    public bool HandleInput(InputEvent @event)
    {
        var battle = parts.Battle;
        var battleHud = parts.BattleHud;
        var info = parts.Info;
        if (parts.Replay is { IsTakingOver: true })
        {
            return !battle.IsOpen;
        }

        var session = parts.Session;
        var context = parts.Context;
        switch (@event)
        {
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }:
                parts.Replay?.Toggle();
                break;
            case InputEventJoypadButton { Pressed: true } button when battle.IsOpen && parts.BattleInput!.HandlePad(button.ButtonIndex):
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Escape } when battle.IsOpen && battleHud.WindowOpen:
                battleHud.CloseWindow(); // the combat settings over the replayed battle (ADR-314)
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Enter or Key.KpEnter or Key.Escape } when battle.IsOpen && battle.Result is not null:
                battleHud.Continue();
                break;
            case InputEventMouseMotion motion when battle.IsOpen:
                parts.BattleInput!.Point(motion.Position); // the hovered stack's numbers in the battle HUD
                return true;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } when battle.IsOpen && battleHud.WindowOpen:
                battleHud.CloseWindow(); // a click beside the combat settings closes them, as in a game
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } click when battle.IsOpen:
                if (session.State.Battle is { } shown && battle.PickPoint(click.Position) is { } point && shown.UnitAt(BattleSpace.ToCell(point)) is { } unit)
                {
                    info.Open(Core.Domain.Info.InfoSheets.BattleStack(shown, unit, info.Detailed), click.Position);
                }

                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } click:
                if (MapSpace.PickTile(parts.Camera, click.Position, session.State.Map, context.Level) is { } pointed
                    && Core.Domain.Info.InfoSheets.MapCell(session.State, context.Viewer ?? session.State.CurrentPlayer.Id, pointed, info.Detailed) is { } sheet)
                {
                    info.Open(sheet, click.Position);
                }

                break;
            case InputEventKey { Pressed: true, Keycode: Key.L } when !battle.IsOpen && session.State.Map.Levels > 1:
                context.SetLevel((context.Level + 1) % session.State.Map.Levels);
                break;
            default:
                return true;
        }

        parts.Root.GetViewport().SetInputAsHandled();
        return true;
    }

    private void ShowReplayState()
    {
        if (parts.ReplayBar is not { } bar || parts.Replay is not { } replay)
        {
            return;
        }

        var battle = parts.Battle;
        bar.Display(new ReplayBarState(
            replay.IsPlaying,
            replay.Status(),
            replay.Player.CurrentTurn.Date.AbsoluteDay,
            replay.Player.LastDay,
            battle.IsOpen,
            replay.CanPlayFromHere(battle.IsOpen),
            replay.Player.IsAtEnd,
            battle.IsOpen && replay.Player.TakesOverFromTheStart, replay.Player.Position));
    }

    /// <summary>Jumps to <paramref name="position"/> (a turn's or day's start), back or forward: the views are built again on a session put there.</summary>
    private void SeekReplay(int position)
    {
        if (!parts.Watching || parts.Replay is not { } replay)
        {
            return;
        }

        replay.Seek(position);
        flow.BeginGame(replay.Player.Session, replay.Player.Record.Map, resume: true);
    }

    /// <summary>
    /// "Skip to the result": the battle's remaining commands run at once with the battle shown instantly, so its result screen comes up; a battle
    /// the core played in one command (the computer's, quick combat) only skips its animation.
    /// </summary>
    private void SkipBattle()
    {
        var battle = parts.Battle;
        if (parts.Replay is null || !battle.IsOpen)
        {
            return;
        }

        var speed = battle.Speed;
        battle.Speed = AnimationSpeed.Instant;
        battle.FinishAnimations();
        parts.Replay.SkipBattle();
        battle.FinishAnimations();
        battle.Speed = speed;
    }

    /// <summary>
    /// "Play from here": in a battle, the battle goes on by hand in a separate game while the replay waits, paused, where it was; on the map,
    /// the viewer is left for <see cref="PlayOn"/>.
    /// </summary>
    private void TakeOver()
    {
        if (!parts.Watching || parts.Replay is not { } replay)
        {
            return;
        }

        if (!parts.Battle.IsOpen)
        {
            PlayOn();
            return;
        }

        if (replay.TakeOver(out var problem) is { } session)
        {
            flow.BeginGame(session, replay.Player.Record.Map, resume: true);
        }
        else if (problem is not null)
        {
            GD.PushWarning($"Replay viewer: {problem}");
            parts.ReplayBar?.SetStatus(Texts.Line("game.replay.battle-refused", ("problem", problem)));
        }
    }

    /// <summary>
    /// "Play from here" on the adventure map: the viewer closes and the game goes on from this command as a game of the player's own, as if a
    /// save cut here were loaded (saves, autosaves, the end screen and the ranking as usual); the replay file does not change. The map is
    /// seen through a person's eyes: the current player's, else the next person's in turn order (a computer's turn plays on first).
    /// </summary>
    private void PlayOn()
    {
        if (parts.Replay?.Player is not { CanPlayOn: true } replay)
        {
            return;
        }

        var session = replay.PlayOn();
        var map = replay.Record.Map;
        parts.StopWatching();
        flow.BeginGame(session, map, resume: true);
        var state = session.State;
        if (ReplayPlayer.PersonToShow(state) is { } person && person != state.CurrentPlayer.Id)
        {
            parts.Context.SetViewer(person);
            parts.MapInput.Select(parts.Focus.FirstHeroOf(person), focus: true);
        }

        parts.Status.Text = Texts.Line("game.replay.taken-over", ("date", state.Date));
    }

    /// <summary>Leaves the battle played on and shows the replay again where it was, paused.</summary>
    private void BackToReplay()
    {
        if (parts.Replay is { } replay && replay.BackToReplay())
        {
            flow.BeginGame(replay.Player.Session, replay.Player.Record.Map, resume: true);
        }
    }
}
