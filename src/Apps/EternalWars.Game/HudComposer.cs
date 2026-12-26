using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The adventure map's HUD (ADR-452): the HUD with its screens and the map's input (<see cref="AdventureInputController"/>) with the walks it
/// orders (<see cref="HeroWalks"/>, ADR-761), the turn timer's
/// panel (ADR-091) and a play-test's cheat panel (ADR-267), placed by the layout (ADR-156, ADR-309).
/// </summary>
internal sealed class HudComposer(GameParts parts)
{
    /// <summary>The HUD over the map, and the map's clicks and keys; the replay viewer's HUD issues no command (ADR-164).</summary>
    public void BuildHud()
    {
        var game = parts.Game!;
        var hud = parts.Hud = new AdventureHud();
        game.AddChild(hud);
        var playing = parts.Playing; // the replay viewer only watches: nothing here issues a command (ADR-164)
        var session = parts.Session;
        hud.HintSkipped += command =>
        {
            var hint = session.State.PendingDecision;
            Callable.From(() =>
            {
                if (playing && parts.Session == session && ReferenceEquals(session.State.PendingDecision, hint)
                    && session.Execute(command) is { IsAccepted: false, Error: { } error })
                {
                    parts.Tell(error);
                }
            }).CallDeferred();
        };
        hud.Bind(parts.Session, parts.Context, parts.World, parts.Camera, playing, parts.Layout, screens: game);
        parts.Status = hud.Status;
        var context = parts.Context;
        var walks = hud.Walks = new HeroWalks(session, context.Playback)
        {
            IsHeld = () => hud.HoldsWalks,
            IsInstant = () => context.Speeds.ForHeroOf(human: true) == AnimationSpeed.Instant,
        };
        context.WalksOn = walks.GoesOn;
        context.Advanced += walks.Advance;
        var mapInput = parts.MapInput = new AdventureInputController(session, context, parts.World, parts.Camera, hud, parts.Info, walks);
        walks.Ended += (_, result) =>
        {
            mapInput.ShowOutcome(result);
            mapInput.RefreshRoute();
        };
        hud.SubscribeWhileInTree<CommandExecuted>(session.Events, mapInput.OnExecuted);
        hud.SubscribeWhileInTree<TurnEnded>(session.Events, e =>
        {
            if (parts.Context.Viewer == e.Player) parts.World.PathPreview.Clear();
        });
        parts.World.VisibilityChanged += mapInput.RefreshRoute;
        hud.HeroSelected += hero => parts.MapInput.Select(hero, focus: true);
        hud.DigRequested += mapInput.Dig;
        hud.MoveRequested += mapInput.MoveAlongRoute;
        parts.Context.ViewerChanged += parts.Info.Close;
        parts.Context.ViewerChanged += mapInput.ForgetHover;
        game.TreeExiting += parts.Info.Close;
        hud.SpellAimed += mapInput.Aim;
        hud.MenuRequested += parts.Menu.Toggle;
        hud.MenuOpen = () => parts.Menu.Visible;
        parts.Screens.ShowHud(hud);
    }

    /// <summary>
    /// The turn timer's clock (ADR-091) over the map and the battle scene; the <see cref="Core.Domain.Game.GameDirector"/> runs it, or on a LAN
    /// client shows the host's (ADR-198).
    /// </summary>
    public void BuildTimer()
    {
        var layer = new CanvasLayer { Name = "TurnTimer", Layer = 4 };
        parts.Game!.AddChild(layer);
        var timer = parts.TimerPanel = new TurnTimerPanel();
        layer.AddChild(timer);
        timer.Bind();
    }

    public void BuildCapture()
    {
        var capture = new MapCapture { Name = "MapCapture" };
        parts.Game!.AddChild(capture);
        var hud = parts.Hud;
        bool Blocked() => parts.Context is null || parts.Menu.Visible || hud.IsScreenOpen || hud.ScreenOverChat || hud.Paused || hud.EndTurnQuestion.Visible
            || parts.Screens.IsSetupShown || parts.Chat?.IsWriting == true || parts.Info.Shown is not null
            || parts.ShowingComputerMoves || parts.Director?.HasTurnToShow == true || parts.Director?.HandOver is not null
            || parts.AutoCombat?.Visible == true || parts.HandOver?.IsOpen == true || parts.Playing && parts.Result.Visible;
        capture.Bind(parts.World, parts.Camera, parts.Context, Blocked, parts.Tell, Core.Data.AtomicFile.Write);
        parts.Camera.KeysBlocked = () => parts.Menu.Visible || hud.IsScreenOpen || hud.Paused || parts.HandOver?.IsOpen == true;
    }

    /// <summary>The cheat panel of a play-test with cheats, over the map's edge away from the HUD's column.</summary>
    public void BuildCheats()
    {
        var layer = new CanvasLayer { Name = "Cheats", Layer = 4 };
        parts.Game!.AddChild(layer);
        var cheats = parts.Cheats = new CheatPanel();
        layer.AddChild(cheats);
        cheats.Bind(parts.Session, () => parts.MapInput.SelectedHero, text => parts.Status.Text = text);
        PlaceCheats();
    }

    /// <summary>Puts the cheat panel on the map's left edge, or its right when the HUD is mirrored (ADR-309).</summary>
    public void PlaceCheats()
    {
        if (!GodotObject.IsInstanceValid(parts.Cheats))
        {
            return;
        }

        var panel = parts.Cheats!;
        if (HudArrangement.SideOf(parts.Layout, HudPart.Minimap) == ScreenSide.Left)
        {
            panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterRight);
            panel.GrowHorizontal = Control.GrowDirection.Begin;
            panel.OffsetRight = -12;
        }
        else
        {
            panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterLeft);
            panel.GrowHorizontal = Control.GrowDirection.End;
            panel.OffsetLeft = 12;
        }
    }
}
