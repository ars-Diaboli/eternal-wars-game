using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

public sealed partial class AdventureInputController
{
    private MoveHeroCommand? _travel;
    private HeroView? _airborne;
    private MoveHeroCommand? _pending;
    private int _steps;
    private bool Moving => SelectedHero is { } id && world.HeroViewOf(id)?.Moving == true;

    public bool TryStop(InputEvent input)
    {
        if (hud.IsScreenOpen || session.State.PendingDecision is not null
            || input is not (InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }
                or InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right }))
        {
            return false;
        }

        if (_pending is not null && _travel is null) return true;
        if (_travel is not { } command)
        {
            if (SelectedHero is not { } hero || !context.PlaysHere(session.State.CurrentPlayer.Id)
                || (!Moving && walks.DestinationOf(hero) is null)) return false;
            walks.CallOff(hero);
            RefreshRoute();
            return true;
        }
        if (_airborne is { } rider)
        {
            CommitFlight(command, Math.Max(1, Mathf.CeilToInt(rider.FlightProgress)));
        }
        else
        {
            _travel = null; // let the step already in progress finish
            RefreshRoute();
        }

        return true;
    }

    private void Travel(HeroPath route, bool continuing = false)
    {
        var hero = session.State.GetHero(route.Hero);
        if (!continuing) _steps = 0;
        var command = new MoveHeroCommand(session.State.CurrentPlayer.Id, hero.Id, route.Destination);
        if (world.HeroViewOf(hero.Id) is not { } rider || rider.StepLength(route.Destination) == 0)
        {
            ShowOutcome(session.Execute(command));
            return;
        }

        if (!hero.IsFlying)
        {
            walks.Walk(command.Player, hero.Id, command.Target);
            return;
        }

        walks.BeginFlight();
        var count = session.Queries.FlightLength(route);
        if (count > 1)
        {
            _travel = command;
            _airborne = rider;
            rider.BeginFlightPreview(route.Steps.Take(count).Select(s => s.Position).ToArray(),
                () => CommitFlight(command, count, continuing: true));
            return;
        }

        // A single flight step may reach a gate or begin an encounter.
        _travel = command with { StopAfter = 1 };
        _pending = _travel;
        var result = session.Execute(_travel);
        if (!result.IsAccepted)
        {
            FinishPending();
            _travel = null;
            RefreshRoute();
        }
        ReportTravel(result);
    }

    private void ReportTravel(CommandResult result)
    {
        if (result.Outcome is MovementOutcome move)
        {
            _steps += move.StepsTaken;
            result = result with { Outcome = move with { StepsTaken = _steps } };
        }
        ShowOutcome(result);
    }

    private void CommitFlight(MoveHeroCommand command, int limit, bool continuing = false)
    {
        if (!ReferenceEquals(_travel, command) || _airborne is not { } rider) return;
        _airborne = null;
        if (session.State.CurrentPlayer.Id != command.Player || session.State.PendingDecision is not null
            || session.State.Battle is not null || session.State.FindHero(command.Hero) is not { IsFlying: true })
        {
            _travel = null;
            rider.EndFlightPreview();
            walks.EndFlight();
            RefreshRoute();
            return;
        }

        var leg = command with { StopAfter = limit };
        _travel = continuing ? leg : null;
        _pending = leg;
        var result = session.Execute(leg);
        if (!result.IsAccepted)
        {
            FinishPending();
            _travel = null;
            RefreshRoute();
        }
        ReportTravel(result);
    }

    // A LAN refusal, disconnect or accepted move with no HeroMoved must also end the visual approach.
    public void Refused()
    {
        walks.Refused();
        if (_pending is null && _airborne is null) return;
        _travel = null;
        if (_airborne is not null) walks.EndFlight();
        _airborne?.EndFlightPreview();
        _airborne = null;
        FinishPending();
        RefreshRoute();
    }

    private void FinishPending()
    {
        if (_pending is not { } sent) return;
        _pending = null;
        walks.EndFlight();
        world.HeroViewOf(sent.Hero)?.EndFlightPreview();
    }

    public void OnExecuted(CommandExecuted executed)
    {
        if (executed.Command == _pending) FinishPending();
        walks.Executed(executed.Command);
        if (_travel is not { } command || command != executed.Command)
        {
            // Includes manual landings, instant travel, directional steps and changes to movement spells.
            if (executed.Command.Player == session.State.CurrentPlayer.Id && session.State.Battle is null)
            {
                RefreshRoute();
            }
            return;
        }
        var rider = world.HeroViewOf(command.Hero);
        if (!executed.ContinueRoute || rider is null || session.State.FindHero(command.Hero) is null)
        {
            _travel = null;
            RefreshRoute();
            return;
        }

        context.AfterPlayback(() => Callable.From(() =>
        {
            if (!ReferenceEquals(command, _travel)) return;
            _travel = null;
            if (GodotObject.IsInstanceValid(hud) && hud.IsInsideTree() && !hud.IsScreenOpen
                && SelectedHero == command.Hero && session.State.CurrentPlayer.Id == command.Player
                && session.State.PendingDecision is null && session.State.Battle is null
                && session.Queries.FindPath(command.Hero, command.Target) is { Steps.Count: > 0 } path)
            {
                Travel(path, continuing: true);
            }
            else if (GodotObject.IsInstanceValid(hud) && hud.IsInsideTree())
            {
                RefreshRoute();
            }
        }).CallDeferred());
    }
}
