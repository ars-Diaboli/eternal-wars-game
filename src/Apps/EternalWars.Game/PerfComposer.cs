using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using Godot;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Game;

/// <summary>
/// The game's timing (ADR-472, <c>tools/perf-game.ps1</c>): with <c>--perf=report</c> and <c>--map=</c> the <see cref="GamePerfProbe"/> starts the
/// map with every colour played by a person here (hot-seat), times it and quits.
/// </summary>
internal sealed class PerfComposer(GameParts parts, IGameFlow flow)
{
    public void StartProbe(string map, string report)
    {
        if (LaunchArguments.PerfBattle is { } fixture)
        {
            parts.ProbeBattleViews = OS.GetCmdlineUserArgs().Contains("--perf-battle-views");
            var combat = new BattlePerfProbe { Name = "BattlePerfProbe" };
            parts.Root.AddChild(combat);
            var reportPath = Path.GetFullPath(report);
            combat.Bind(text => Core.Data.AtomicFile.WriteAllText(reportPath, text),
                (name, png) => Core.Data.AtomicFile.Write(Path.Combine(Path.GetDirectoryName(reportPath)!, name), stream => stream.Write(png)),
                fixture, () => Start(Path.GetFullPath(map)),
                () => parts.Screens.Loading.Visible || parts.World.PreparingViewers,
                () => (parts.Session, parts.Battle), flow.LeaveGame, parts.Audio.Quit);
            return;
        }

        var probe = new GamePerfProbe { Name = "PerfProbe" };
        parts.Root.AddChild(probe);
        probe.Bind(
            new GamePerfHost(
                () => Start(Path.GetFullPath(map)), Contents, Look, EndTurn, () => parts.World.LastObjectRebuild, () => parts.World.ObjectBatches,
                // At high frame rates the settling frames can end during the loading fade.
                () => parts.Screens.Loading.Visible || parts.World.PreparingViewers
                    || (GodotObject.IsInstanceValid(parts.Hud) && parts.Hud.TownScreen.Scene is { } town && GodotObject.IsInstanceValid(town) && town.IsPreparing),
                parts.Audio.Quit, flow.LeaveGame, parts.Interface.Graphics, LaunchArguments.PerfSwitches ?? 8),
            Path.GetFullPath(report));
    }

    private void Start(string map)
    {
        var options = GameOptions.Default with
        {
            Seed = LaunchArguments.Seed ?? 1,
            PlayTest = LaunchArguments.PerfReveal ? new PlayTestRules { Reveal = true } : null,
        };
        parts.Screens.Loading.Begin(Texts.Line("loading.adventure"));
        parts.Screens.Loading.Stage(Texts.Line("loading.map"), 0.06f);
        var state = MapConverter.ToGameState(MapSerializer.Load(map), GameContent.All, options);
        state.Setup.AssignControllers(state.Players.ToDictionary(p => p.Id, _ => true));
        parts.Generated = null;
        parts.Campaign = null;
        flow.StartGame(state);
        if (LaunchArguments.PerfZoom is { } distance)
        {
            parts.Camera.Show(parts.Camera.View with { Distance = distance });
        }
    }

    /// <summary>The map's size, levels, players and objects (the scenery among them) and the ground clutter drawn.</summary>
    private string Contents()
    {
        var state = parts.Session.State;
        var map = state.Map;
        return $"{map.Name} ({(LaunchArguments.PerfReveal ? "fully revealed" : "normal sight")}, {parts.Root.GetViewport().GetVisibleRect().Size}), {map.Width} × {map.Height}, {map.Levels} level(s), {state.Players.Count} people, {state.Objects.Count} objects "
            + $"({state.Objects.Count(o => o.Definition.Kind == MapObjectKind.Scenery)} scenery), {parts.World.ClutterPieces} clutter pieces"
            + FormattableString.Invariant($", zoom {parts.Camera.FocusDistance:0.##} m");
    }

    /// <summary>The camera over a point of the map's shown level, given as a fraction of its width and height.</summary>
    private void Look(Vector2 at)
    {
        var map = parts.Session.State.Map;
        parts.Camera.FocusOn(MapSpace.ToWorld(new MapPosition((int)(at.X * (map.Width - 1)), (int)(at.Y * (map.Height - 1)), parts.Context.Level)));
    }

    /// <summary>End turn, as the button does once its question is answered.</summary>
    private bool EndTurn() => parts.Session.Execute(new EndTurnCommand(parts.Session.State.CurrentPlayer.Id)).IsAccepted;
}
