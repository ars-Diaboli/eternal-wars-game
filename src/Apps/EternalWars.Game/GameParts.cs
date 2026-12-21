using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Network;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI;
using EternalWars.Godot.UI.Battle;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Setup;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// What the game app's composers share (ADR-452, as the editor's <c>EditorParts</c>, ADR-288). The parts kept for the whole run (the app's node,
/// the screens and the menu, the information window, the budget overlay, the settings, the save folder) are made once by <see cref="Main"/>; the
/// game's own (the session, its director and views, the HUD, the battle scene, the panels over them) are made again by each
/// <see cref="SessionComposer.BeginGame"/> and dropped by <see cref="SessionComposer.LeaveGame"/>. A composer reads them here when it runs, so it
/// always works on the game shown.
/// </summary>
internal sealed class GameParts
{
    /// <summary>The app's node: the 3D scene the game's views and every screen go into.</summary>
    public Node3D Root { get; set; } = null!;

    /// <summary>Which screen is shown: the screens before a game, the menu, the map or the battle scene (ADR-222).</summary>
    public GameScreens Screens { get; set; } = null!;

    /// <summary>The F10 menu: above everything, also above the battle scene and its HUD (<see cref="GameScreens"/>).</summary>
    public GameMenuPanel Menu => Screens.Menu;

    /// <summary>The right-click information window (ADR-154), above every screen, for the whole run.</summary>
    public InfoWindow Info { get; } = new();

    /// <summary>The rendering budget overlay (ADR-308), F3, for the whole run.</summary>
    public BudgetOverlay Budget { get; } = new();

    /// <summary>Serializes and writes the autosaves in the order they were taken, off the game's thread (ADR-532).</summary>
    public AutosaveWriter Autosaves { get; } = new();

    public string SaveFolder { get; set; } = "";

    public string SettingsPath { get; set; } = "";

    public SpeedSettings Speeds { get; set; } = SpeedSettings.Default;

    public InterfaceSettings Interface { get; set; } = InterfaceSettings.Default;

    public LayoutSettings Layout { get; set; } = LayoutSettings.Default;

    /// <summary>The volumes (ADR-486), from the settings file.</summary>
    public AudioSettings AudioSettings { get; set; } = AudioSettings.Default;

    /// <summary>Everything the game sounds (ADR-486), on the root for the app's life.</summary>
    public EternalWars.Godot.Shared.Audio.AudioDirector Audio { get; } = new() { Name = "Audio" };

    // The game shown, made again by each BeginGame.
    public GameSession Session { get; set; } = null!;

    /// <summary>The game's node: its world, HUD, battle scene and panels; null outside a game.</summary>
    public Node3D? Game { get; set; }

    /// <summary>The map the game started from: saves replay from it (ADR-058).</summary>
    public MapDocument InitialMap { get; set; } = null!;

    /// <summary>How the map of the game being played was generated (null for a hand-made map); saves keep it.</summary>
    public GenerationInfo? Generated { get; set; }

    /// <summary>The campaign the game being played is a map of; null for a single game.</summary>
    public ActiveCampaign? Campaign { get; set; }

    /// <summary>The game's computer players, turn timer and the colours played here (ADR-222); null outside a game.</summary>
    public GameDirector? Director { get; set; }

    /// <summary>Where the map's camera goes and which hero is selected (ADR-231); null outside a game.</summary>
    public MapFocus Focus { get; set; } = null!;

    /// <summary>When the game shown is autosaved (ADR-231); null outside a game.</summary>
    public AutosaveSchedule? Autosave { get; set; }

    public MapViewContext Context { get; set; } = null!;

    public AdventureWorldView World { get; set; } = null!;

    public StrategyCamera Camera { get; set; } = null!;

    /// <summary>The adventure map's light and air (ADR-488, ADR-489).</summary>
    public AtmosphereView Atmosphere { get; set; } = null!;

    public Label Status { get; set; } = null!;

    /// <summary>The adventure map's HUD and its screens; its parts move as the layout says (ADR-156).</summary>
    public AdventureHud Hud { get; set; } = null!;

    /// <summary>The adventure map's clicks and keys, and the selected hero.</summary>
    public AdventureInputController MapInput { get; set; } = null!;

    public BattleView3D Battle { get; set; } = null!;

    public bool ProbeBattleViews { get; set; }

    public BattleHud BattleHud { get; set; } = null!;

    public BattleInputController? BattleInput { get; set; }

    public AutoCombatPanel? AutoCombat { get; set; }

    public TurnTimerPanel? TimerPanel { get; set; }

    /// <summary>The hot-seat hand-over screen of a tournament (ADR-366); null in the replay viewer.</summary>
    public HandOverPanel? HandOver { get; set; }

    public GameResultPanel Result { get; set; } = null!;

    /// <summary>The cheat panel of a play-test with cheats; null without one.</summary>
    public CheatPanel? Cheats { get; set; }

    // A LAN game (ADR-192 to ADR-199).

    /// <summary>The LAN game this computer hosts; null otherwise.</summary>
    public GameHost? Host { get; set; }

    /// <summary>The LAN game this computer has joined (its lobby, then its game); null otherwise.</summary>
    public GameClient? Client { get; set; }

    /// <summary>The chat over the map in a LAN game; null otherwise.</summary>
    public ChatPanel? Chat { get; set; }

    /// <summary>Why a LAN game is paused, over the map and the battle; null outside a LAN game.</summary>
    public PausePanel? Pause { get; set; }

    // The replay viewer (ADR-164).

    /// <summary>The replay being watched (or a battle played on from it, <see cref="ReplayController.IsTakingOver"/>); null while playing a game.</summary>
    public ReplayController? Replay { get; set; }

    public ReplayControlBar? ReplayBar { get; set; }

    /// <summary>The viewer's speed, kept for the next replay watched.</summary>
    public AnimationSpeed ReplaySpeed { get; set; } = AnimationSpeed.Normal;

    /// <summary>Whether a game is played (not a replay watched, nor a battle played on from one).</summary>
    public bool Playing => Replay is null;

    /// <summary>Whether a replay is watched (ADR-164): the record's commands play one at a time; nothing else issues one.</summary>
    public bool Watching => Replay is { IsTakingOver: false };

    /// <summary>Back to playing games: the viewer's state goes.</summary>
    public void StopWatching() => (Replay, ReplayBar) = (null, null);

    /// <summary>Whether computer heroes' moves are still being shown: the next turn, the AI and the turn clock wait for them.</summary>
    public bool ShowingComputerMoves => Context is not null && Context.IsShowingComputer;

    /// <summary>"battle" while the battle scene is open, for the budget log's lines (ADR-308); null otherwise.</summary>
    public string? BattleShown() => GodotObject.IsInstanceValid(Battle) && Battle.IsOpen ? "battle" : null;

    /// <summary>
    /// The person's records file (ADR-491): in the user folder; a run with saves of its own (a play-test, a smoke run's <c>--saves</c>) keeps
    /// its own records beside them, so it never counts into the person's.
    /// </summary>
    public string RecordsPath => Path.Combine(
        SaveFolder == ProjectSettings.GlobalizePath(SaveComposer.SavesFolder) ? ProjectSettings.GlobalizePath("user://") : SaveFolder,
        EternalWars.Core.Data.Records.ProfileRecordsFile.FileName);

    /// <summary>The save folder once the autosaves taken so far are written: what is listed, loaded or deleted there is what the player saw last.</summary>
    public string SettledSaveFolder()
    {
        Autosaves.WaitForWrites();
        return SaveFolder;
    }

    /// <summary>A line on the status line, while a game is shown.</summary>
    public void Tell(string text)
    {
        if (Status is not null)
        {
            Status.Text = text;
        }
    }
}
