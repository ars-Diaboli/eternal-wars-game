using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The adventure map's world (ADR-452): the view context with the eyes it is drawn through, the 3D world, the sun and the camera, and where the
/// camera goes and which hero is selected as the game goes on (<see cref="MapFocus"/>, ADR-090, ADR-231): a turn shown, a map event's place, a
/// hero walking, teleported or gone. The camera glides to a turn's hero, a map event's place and a computer's hero coming into sight (ADR-485);
/// it jumps only to another level.
/// </summary>
internal sealed class WorldComposer(GameParts parts)
{
    /// <summary>The view context, the world, the sun and the camera of the game being begun; the sun, for the town scene.</summary>
    public DirectionalLight3D Build(GameDirector director)
    {
        var game = parts.Game!;
        var state = parts.Session.State;
        var interfaceSettings = parts.Interface;
        parts.Context = new MapViewContext(state, parts.Session.Events, parts.Playing ? director.Viewer() : parts.Replay!.Viewer(state))
        {
            MapEdge = interfaceSettings.MapEdge, FogLook = interfaceSettings.Fog, ShowGrid = interfaceSettings.ShowGrid, GroundClutter = interfaceSettings.GroundClutter,
            ShowObjectLabels = interfaceSettings.ShowObjectLabels,
            ShowHints = interfaceSettings.Hints,
            PlaysElsewhere = director.PlaysElsewhere,
            LowGround = GraphicsLevel.Of(interfaceSettings.Graphics) == GraphicsLevel.Low,
            ModelTextures = GraphicsLevel.Of(interfaceSettings.Graphics).ModelTextures, // the models' texture set, from the next game begun (ADR-552)
        };

        parts.World = new AdventureWorldView { Name = "World" };
        game.AddChild(parts.World);
        parts.World.Bind(parts.Context);

        var sun = new DirectionalLight3D { Name = "Sun", RotationDegrees = new Vector3(-55, -35, 0), ShadowEnabled = true };
        game.AddChild(sun);
        parts.Camera = new StrategyCamera { Name = "Camera", DepthOfField = interfaceSettings.CinematicDepthOfField };
        game.AddChild(parts.Camera);
        parts.Camera.Bind(parts.Context);

        // A game begun from inside another ("Play again", a load) would otherwise keep the old game's camera, freed at the end of the frame.
        parts.Camera.MakeCurrent();

        // The week's light, the bloom and, with the setting, the atmosphere (ADR-488, ADR-489), drawn through the strategy camera; under the world,
        // so a town scene or a battle in its place hides it and stops its work with the map's (ADR-530).
        parts.Atmosphere = new AtmosphereView { Scaling = interfaceSettings.Scaling };
        parts.World.AddChild(parts.Atmosphere);
        var camera = parts.Camera;
        parts.Atmosphere.Bind(parts.Context, sun, camera, () => camera.Target, interfaceSettings.Atmosphere, GraphicsLevel.Of(interfaceSettings.Graphics));
        return sun;
    }

    /// <summary>The camera and the selection follow the game: a map event's question, a hero walking where it is seen, a hero gone or teleported.</summary>
    public void Follow()
    {
        var game = parts.Game!;
        var events = parts.Session.Events;
        game.SubscribeWhileInTree<DecisionRequested>(events, e =>
        {
            // Not another person's question of a simultaneous day (ADR-366), nor a hint the card answers unseen (ADR-474).
            if (parts.Session.InShownTurn && !(e.Decision is MapEventDecision { Hint: true } && !parts.Context.ShowHints))
            {
                FocusOnEventPlace(e.Decision);
            }
        });
        parts.Context.HeroStepShown += FollowStep;
        game.SubscribeWhileInTree<HeroDefeated>(events, e => Reselect(e.Hero));
        game.SubscribeWhileInTree<HeroDismissed>(events, e => Reselect(e.Hero));
        game.SubscribeWhileInTree<HeroTeleported>(events, e =>
        {
            if (MapFocus.AfterTeleport(e, parts.MapInput.SelectedHero, parts.Context.Level) is { } to)
            {
                parts.Context.SetLevel(to.Level);
                parts.Camera.FocusOn(MapSpace.ToWorld(to));
            }
        });
    }

    // On a one-layout budget stage at most two upcoming local starting areas. No hidden nodes are attached.
    public void PrepareNext(PlayerId player)
    {
        if (parts.Host is not null || parts.Client is not null || parts.Director is not { } director ||
            parts.Hud.TownScreen.Scene is not { KeptLayouts: 1 })
        {
            return;
        }

        var players = parts.Session.State.Players;
        var upcoming = new List<PlayerId>(2);
        var index = players.TakeWhile(p => p.Id != player).Count();
        for (var i = 1; i < players.Count && upcoming.Count < 2; i++)
        {
            var next = players[(index + i) % players.Count];
            if (!next.IsDefeated && director.PlaysHere(next.Id))
            {
                upcoming.Add(next.Id);
            }
        }

        parts.World.PrepareViewers(upcoming);
    }

    /// <summary>Hot-seat: the map is drawn through the eyes of whoever plays now, with their planned hero or first hero selected.</summary>
    public void ShowTurn(PlayerId player)
    {
        if (!parts.Focus.StillTheTurnOf(player))
        {
            return; // the turn has passed on meanwhile
        }

        parts.Context.SetViewer(player);
        PrepareNext(player);
        parts.MapInput.Select(parts.MapInput.PlannedHero(player) ?? parts.Focus.FirstHeroOf(player), focus: true);
        FocusOnEventPlace(parts.Session.State.PendingDecision);
    }

    /// <summary>
    /// A turn-start message or question of a map event moves the camera to what it concerns (EVT-2 f): a town, a revealed area, a hero given.
    /// Not while the computer's moves are still shown; the turn's showing comes back to it.
    /// </summary>
    private void FocusOnEventPlace(PendingDecision? decision)
    {
        if (parts.Focus.EventPlace(decision, parts.ShowingComputerMoves) is { } place)
        {
            Look(place);
        }
    }

    /// <summary>A hero left the map: when it was the selected one, the current player's first hero is selected instead.</summary>
    private void Reselect(HeroId gone)
    {
        if (parts.Focus.Reselects(gone, parts.MapInput.SelectedHero, out var next))
        {
            parts.MapInput.Select(next, focus: false);
        }
    }

    /// <summary>The camera follows a hero starting to walk where the player can see it, when <see cref="MapFocus"/> says (ADR-090, ADR-164).</summary>
    private void FollowStep(Core.Domain.Heroes.Hero hero, MapPosition to)
    {
        if (parts.Focus.Follows(hero, to, parts.Speeds.ShowComputerHeroes, parts.Context.Level, parts.Context.IsInSight))
        {
            Look(to);
        }
    }

    /// <summary>The camera glides to <paramref name="place"/> (ADR-485), or jumps there on another level.</summary>
    private void Look(MapPosition place)
    {
        if (parts.Context.Level != place.Level)
        {
            parts.Context.SetLevel(place.Level);
            parts.Camera.FocusOn(MapSpace.ToWorld(place));
        }
        else
        {
            parts.Camera.GlideTo(MapSpace.ToWorld(place));
        }
    }
}
