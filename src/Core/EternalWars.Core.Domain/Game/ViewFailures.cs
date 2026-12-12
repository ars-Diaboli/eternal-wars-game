using System.Runtime.ExceptionServices;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// What the session's outside subscribers (<see cref="GameSession.Events"/>: views, tools, a LAN host) throw while a command runs or the game
/// starts (ADR-524). It is held, not thrown into the rules, so the rules finish the command, the session logs it and settles the game, and
/// only then hands it to the caller: one failure as it was thrown (its stack kept), several as one <see cref="AggregateException"/> in the
/// order they were thrown, as the event bus does (ADR-446). Outside a command (a LAN client's host updates) nothing is held and the outside
/// bus's failures go up through the rules' bus as before.
/// </summary>
internal sealed class ViewFailures
{
    private int _depth; // commands running, the outermost first: a view may give a command of its own while it hears one
    private List<ExceptionDispatchInfo>? _held;

    /// <summary>Holds the outside subscribers' failures until <see cref="Scope.Rethrow"/> of the outermost scope; disposing it drops what is left.</summary>
    public Scope Hold()
    {
        _depth++;
        return new Scope(this);
    }

    /// <summary>Publishes <paramref name="event"/> on <paramref name="outside"/>; while a scope holds, what its subscribers throw is kept.</summary>
    public void Publish(EventBus outside, IEvent @event)
    {
        if (_depth == 0)
        {
            outside.Publish(@event);
            return;
        }

        try
        {
            outside.Publish(@event);
        }
        catch (AggregateException several)
        {
            foreach (var inner in several.Flatten().InnerExceptions)
            {
                (_held ??= []).Add(ExceptionDispatchInfo.Capture(inner));
            }
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            (_held ??= []).Add(ExceptionDispatchInfo.Capture(e));
        }
    }

    public readonly struct Scope(ViewFailures owner) : IDisposable
    {
        /// <summary>The outermost scope throws what was held; an inner one (a view's own command) leaves it to the outermost.</summary>
        public void Rethrow()
        {
            if (owner._depth != 1 || owner._held is not { } held)
            {
                return;
            }

            owner._held = null;
            if (held.Count == 1)
            {
                held[0].Throw();
            }

            throw new AggregateException($"{held.Count} event handlers failed.", held.Select(f => f.SourceException));
        }

        /// <summary>
        /// Ends the scope. The outermost drops what it still holds, which happens only when a rule's own exception is on its way up: that goes
        /// up as itself, the bug to see, and the views' failures of the half-done command go with the command.
        /// </summary>
        public void Dispose()
        {
            if (--owner._depth == 0)
            {
                owner._held = null;
            }
        }
    }
}
