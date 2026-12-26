using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The moves this screen's player orders on the map, carried out at the pace the map shows them (ADR-761): the next step of a route runs in the
/// rules once the hero has walked the one before. So what a visit brings (goods, a sound, a card, a battle) comes when the hero stands next to the
/// place, and a new order takes the hero from the tile it has reached. At instant speed a route is one command, as the computer's are.
/// </summary>
/// <remarks>
/// One hero walks at a time: an order for another waits for the first to finish, so a player may plan the next move meanwhile. On a LAN client a
/// step is done when the host has sent it back (<see cref="Executed"/>), so the next one is sent ahead by the time that takes.
/// </remarks>
public sealed class HeroWalks(GameSession session, WalkPlayback playback)
{
    /// <summary>Orders waiting for the hero under way, first come, first served.</summary>
    private readonly List<Order> _orders = [];

    /// <summary>The order being carried out, and its route (null for a key's step).</summary>
    private Order? _order;

    private RouteFollower? _route;

    /// <summary>The step a LAN client waits for, when it was sent, and how long the last one took to come back.</summary>
    private GameCommand? _sent;

    private double _sentAt;
    private double _delay;

    /// <summary>When the last step made has been walked, on the playback's clock.</summary>
    private double _walked;

    /// <summary>The hero who made the last step, and whether the key it was asked with is still held.</summary>
    private HeroId? _walker;

    private Func<bool>? _isKeyHeld;

    /// <summary>What waits for the heroes to stand still, and the day it was asked on.</summary>
    private (Action Run, GameDate Day)? _still;

    private bool _running;
    private bool _inFlight;

    // The flight preview starts before the landing command. Wait for both that
    // command and its booked final approach before allowing the turn to end.
    public void BeginFlight() => _inFlight = true;

    public void EndFlight()
    {
        _inFlight = false;
        _walked = Math.Max(_walked, playback.End);
    }

    /// <summary>Whether something holds the map (a card, a question, a screen, a battle): no step starts until it is gone.</summary>
    public Func<bool> IsHeld { get; init; } = () => false;

    /// <summary>Whether this screen's heroes move at once, without a walk to wait for.</summary>
    public Func<bool> IsInstant { get; init; } = () => false;

    /// <summary>A player's order is carried out, or stopped on the way: its outcome or refusal. An order called off tells nothing.</summary>
    public event Action<PlayerId, CommandResult>? Ended;

    /// <summary>Whether a hero is still walking, or about to.</summary>
    public bool IsWalking => _inFlight || _order is not null || _sent is not null || _orders.Count > 0 || playback.Now < _walked;

    /// <summary>Where <paramref name="hero"/> is on its way to; null when it has no route.</summary>
    public MapPosition? DestinationOf(HeroId hero) => _order?.Hero == hero ? _order.Target : _orders.Find(o => o.Hero == hero)?.Target;

    /// <summary>The hero walks to <paramref name="target"/>, as far as its movement goes: from the tile it has reached, if it is under way.</summary>
    public void Walk(PlayerId player, HeroId hero, MapPosition target)
    {
        CallOff(hero);
        Give(new Order(player, hero, target, default, session.State.Date));
    }

    /// <summary>
    /// A key's step, after the steps pressed before it; it ends a route. A held key repeats faster than the hero walks: with
    /// <paramref name="isHeld"/>, which tells whether the key is still down, only one such step waits, so the hero stops soon after it is let go.
    /// </summary>
    public void Step(PlayerId player, HeroId hero, Direction direction, Func<bool>? isHeld = null)
    {
        if (isHeld is not null || DestinationOf(hero) is not null)
        {
            CallOff(hero);
        }

        _isKeyHeld = isHeld;
        Give(new Order(player, hero, null, direction, session.State.Date));
    }

    /// <summary>The hero stops on the tile it is stepping onto; nothing waits for it any more (<see cref="WhenStill"/>).</summary>
    public void CallOff(HeroId hero)
    {
        _orders.RemoveAll(o => o.Hero == hero);
        if (_order?.Hero == hero)
        {
            Drop();
        }

        _still = null;
    }

    /// <summary>
    /// Runs <paramref name="action"/> once every order is carried out and walked, at once when no hero walks. A new order, a window that opens on
    /// the way or at its end, and the end of the day take it back.
    /// </summary>
    public void WhenStill(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsWalking)
        {
            _still = (action, session.State.Date);
        }
        else
        {
            action();
        }
    }

    /// <summary>
    /// Whether <paramref name="hero"/> walks on after the step it is making, so the walk does not slow down for it; null when this screen did not
    /// order that step.
    /// </summary>
    public bool? GoesOn(HeroId hero)
    {
        if (_walker != hero)
        {
            return null;
        }

        if (_route is null || _order?.Hero != hero)
        {
            return _orders.Exists(o => o.Hero == hero) || _isKeyHeld?.Invoke() == true;
        }

        return CanAffordStep(hero) && !IsHeld();
    }

    /// <summary>
    /// A frame of <paramref name="seconds"/> has passed: the next step starts when the last one has been walked by the next frame, so the walk goes
    /// on without a pause.
    /// </summary>
    public void Advance(double seconds) => Run(seconds);

    /// <summary>A LAN client: the host has run <paramref name="command"/>, and what it did has arrived.</summary>
    public void Executed(GameCommand command)
    {
        if (_sent is null || !_sent.Equals(command))
        {
            return;
        }

        _sent = null;
        _delay = playback.Now - _sentAt;
        _walked = playback.End;

        // The host tells no outcome; a hero that did not move met something, which tells itself.
        Took(_route?.HasMoved == true ? CommandResult.Accepted(MoveResult.Moved) : CommandResult.Sent());
    }

    /// <summary>
    /// A LAN client: the host refused a command (a step that reached it in a pause, too) or the link is gone, so no step may be waited for. The
    /// refusal may have been for something else; the hero then stops as well, and can be sent on.
    /// </summary>
    public void Refused()
    {
        if (_sent is not null)
        {
            _sent = null;
            _orders.Clear();
            Drop();
            _still = null;
        }
    }

    private void Give(Order order)
    {
        _still = null;
        if (CanAct(order))
        {
            _orders.Add(order);
            Run(0);
        }
        else
        {
            Ended?.Invoke(order.Player, session.Execute(CommandOf(order))); // the game says why not
        }
    }

    private void Run(double ahead)
    {
        if (_running)
        {
            return; // an order given by what a step brought: the loop below takes it up
        }

        _running = true;
        try
        {
            while (!_inFlight && _sent is null && playback.Now + Math.Max(ahead, _delay) >= _walked && GoOn())
            {
            }
        }
        finally
        {
            _running = false;
        }
    }

    /// <summary>Does the next thing there is to do; false when there is nothing, or the map is held.</summary>
    private bool GoOn()
    {
        // The turn may have ended, the day too, or the hero be gone since an order was given: it is over then, even while the map is held.
        _orders.RemoveAll(o => !CanAct(o));
        if (_order is { } current && !CanAct(current))
        {
            Drop();
        }

        if (_order is null && _orders.Count == 0)
        {
            FinishStill();
            return false;
        }

        if (IsHeld())
        {
            _still = null;
            return false;
        }

        if (_order is null)
        {
            _order = _orders[0];
            _orders.RemoveAt(0);
            Begin(_order);
        }
        else
        {
            Continue(_order);
        }

        return true;
    }

    /// <summary>Runs what waited for the heroes, once the last step has been walked to its end (it is made a frame before).</summary>
    private void FinishStill()
    {
        if (_still is not { } still || playback.Now < _walked)
        {
            return;
        }

        _still = null;
        if (!IsHeld() && still.Day == session.State.Date)
        {
            still.Run();
        }
    }

    private void Begin(Order order)
    {
        if (order.Target is not { } target || IsInstant())
        {
            Do(CommandOf(order));
        }
        else if (session.Queries.FindPath(order.Hero, target) is { } path)
        {
            _route = new RouteFollower(session.State, path);
        }
        else
        {
            Finish(CommandResult.Accepted(new MovementOutcome(0, MoveResult.NoPath, Arrived: false)));
        }
    }

    private void Continue(Order order)
    {
        if (_route!.Next() is not { } step)
        {
            Finish(CommandResult.Accepted(_route.Outcome));
        }
        else if (!CanAffordStep(order.Hero))
        {
            _route.Took(MoveResult.NotEnoughMovementPoints); // no command for a step that cannot be made
            Finish(CommandResult.Accepted(_route.Outcome));
        }
        else
        {
            Do(new StepHeroCommand(order.Player, order.Hero, step.Direction, step.Passing));
        }
    }

    private void Do(GameCommand command)
    {
        var order = _order!;
        _walker = order.Hero;
        CommandResult result;
        try
        {
            result = session.Execute(command);
        }
        catch
        {
            Drop(); // a view failed after the step was made: it is not made again
            throw;
        }

        if (result.IsSent)
        {
            (_sent, _sentAt) = (command, playback.Now);
            return;
        }

        _walked = playback.End;
        if (ReferenceEquals(_order, order)) // not called off by what the step brought
        {
            Took(result);
        }
    }

    /// <summary>The order's step came back with <paramref name="result"/>.</summary>
    private void Took(CommandResult result)
    {
        if (_order is null)
        {
            return;
        }

        if (_route is null || result.Outcome is not MoveResult moved)
        {
            Finish(result);
            return;
        }

        _route.Took(moved);
        if (_route.Outcome is { } outcome)
        {
            Finish(CommandResult.Accepted(outcome));
        }
    }

    private void Finish(CommandResult result)
    {
        var player = _order!.Player;
        Drop();
        Ended?.Invoke(player, result);
    }

    private void Drop() => (_order, _route) = (null, null);

    /// <summary>The order as one command: a key's step, or a whole route.</summary>
    private static GameCommand CommandOf(Order order) => order.Target is { } target
        ? new MoveHeroCommand(order.Player, order.Hero, target)
        : new StepHeroCommand(order.Player, order.Hero, order.Direction);

    /// <summary>Whether the turn the order was given in still runs, with its hero on the map.</summary>
    private bool CanAct(Order order) => session.State is { Outcome: null } state && state.Date == order.Day && state.IsTurnOf(order.Player)
        && state.MapHero(order.Hero)?.Owner == order.Player;

    private bool CanAffordStep(HeroId hero) => HeroMovementService.CanAffordStep(session.State.MapHero(hero)?.MovementPoints ?? 0);

    /// <summary>A route to <see cref="Target"/>, or without one a step in <see cref="Direction"/>, given on <see cref="Day"/>.</summary>
    private sealed record Order(PlayerId Player, HeroId Hero, MapPosition? Target, Direction Direction, GameDate Day);
}
