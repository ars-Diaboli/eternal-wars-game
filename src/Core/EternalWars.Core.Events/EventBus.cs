using System.Runtime.ExceptionServices;

namespace EternalWars.Core.Events;

/// <summary>
/// Synchronous, single-threaded, deterministic event bus.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Handlers run in subscription order, on the publishing thread.</item>
/// <item>Events published from inside a handler are queued and dispatched after the current
/// event has reached every handler (breadth-first). This keeps ordering predictable: all
/// reactions to <c>A</c> are seen before anything <c>A</c>'s reactions caused.</item>
/// <item>Subscribing during dispatch is safe and applies from the next event; a handler unsubscribed during dispatch is not called again,
/// not even for the current event.</item>
/// <item>A handler that throws does not stop the dispatch: the state has already changed when an event is published, so the event's other
/// handlers and every queued event still run, and the views and services that follow the state stay in step with it. Once the queue is
/// empty the outermost <see cref="Publish{TEvent}"/> throws what failed: one exception as it was thrown (its stack kept), several as one
/// <see cref="AggregateException"/> in the order they were thrown. The bus is ready for the next event afterwards.</item>
/// </list>
/// Each concrete event type's handlers are worked out when it is first published and kept; a subscription added or removed mends the kept
/// lists it belongs in (a new array each time: a list being walked never changes), so a publish allocates nothing (ADR-539).
/// The bus is intentionally not thread-safe: the game simulation is turn-based and runs on one thread.
/// </remarks>
public sealed class EventBus : IEventBus
{
    private readonly List<Subscription> _subscriptions = [];
    private readonly Queue<IEvent> _pending = new();
    private readonly Dictionary<Type, Handlers> _byEventType = []; // concrete event type -> its subscriptions, in subscription order
    private bool _dispatching;

    public void Publish<TEvent>(TEvent @event)
        where TEvent : IEvent
    {
        ArgumentNullException.ThrowIfNull(@event);

        _pending.Enqueue(@event);
        if (_dispatching)
        {
            return;
        }

        _dispatching = true;
        List<ExceptionDispatchInfo>? failures = null;
        try
        {
            while (_pending.TryDequeue(out var next))
            {
                Dispatch(next, ref failures);
            }
        }
        finally
        {
            _pending.Clear();
            _dispatching = false;
        }

        if (failures is null)
        {
            return;
        }

        if (failures.Count == 1)
        {
            failures[0].Throw();
        }

        throw new AggregateException($"{failures.Count} event handlers failed.", failures.Select(f => f.SourceException));
    }

    public IDisposable Subscribe<TEvent>(IEventHandler<TEvent> handler)
        where TEvent : IEvent
    {
        ArgumentNullException.ThrowIfNull(handler);

        var subscription = new Subscription(this, typeof(TEvent), e => handler.Handle((TEvent)e));
        _subscriptions.Add(subscription);

        // The newest subscription comes last in every kept list it belongs in, as it does in the subscription order.
        foreach (var (eventType, handlers) in _byEventType)
        {
            if (subscription.EventType.IsAssignableFrom(eventType))
            {
                handlers.All = [.. handlers.All, subscription];
            }
        }

        return subscription;
    }

    /// <summary>Hands <paramref name="event"/> to its handlers; what one throws is kept in <paramref name="failures"/> and the others still run.</summary>
    private void Dispatch(IEvent @event, ref List<ExceptionDispatchInfo>? failures)
    {
        var eventType = @event.GetType();
        var handlers = _byEventType.TryGetValue(eventType, out var kept) ? kept : HandlersOf(eventType);

        // The array is never changed (a new one replaces it), so handlers may subscribe and unsubscribe while it is walked.
        foreach (var subscription in handlers.All)
        {
            if (!subscription.IsActive)
            {
                continue;
            }

            try
            {
                subscription.Invoke(@event);
            }
            catch (AggregateException nested)
            {
                // Another bus's failures (the session's views hear the rules' events on a bus of their own): each one counts as one here, so a
                // single failure still comes out as itself.
                foreach (var inner in nested.Flatten().InnerExceptions)
                {
                    (failures ??= []).Add(ExceptionDispatchInfo.Capture(inner));
                }
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                (failures ??= []).Add(ExceptionDispatchInfo.Capture(e));
            }
        }
    }

    /// <summary>
    /// The subscriptions an event type reaches, worked out and kept the first time it is published (apart from <see cref="Dispatch"/>, so the
    /// lambda's captured type costs nothing on the way that finds them kept).
    /// </summary>
    private Handlers HandlersOf(Type eventType)
    {
        var handlers = new Handlers { All = [.. _subscriptions.Where(s => s.EventType.IsAssignableFrom(eventType))] };
        _byEventType[eventType] = handlers;
        return handlers;
    }

    private void Remove(Subscription subscription)
    {
        if (!_subscriptions.Remove(subscription))
        {
            return;
        }

        foreach (var handlers in _byEventType.Values)
        {
            if (Array.IndexOf(handlers.All, subscription) >= 0)
            {
                handlers.All = Array.FindAll(handlers.All, s => s != subscription);
            }
        }
    }

    /// <summary>An event type's subscriptions, in subscription order; the array is replaced, never changed.</summary>
    private sealed class Handlers
    {
        public Subscription[] All { get; set; } = [];
    }

    private sealed class Subscription(EventBus owner, Type eventType, Action<IEvent> invoke) : IDisposable
    {
        public Type EventType { get; } = eventType;

        public bool IsActive { get; private set; } = true;

        public void Invoke(IEvent @event) => invoke(@event);

        public void Dispose()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            owner.Remove(this);
        }
    }
}
