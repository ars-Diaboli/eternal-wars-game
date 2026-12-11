using System.Diagnostics;
using Godot;

namespace EternalWars.Godot.Shared.Events;

/// <summary>
/// What the views' handlers cost while a probe asks (ADR-521): every handler subscribed with
/// <see cref="NodeEventExtensions.SubscribeWhileInTree{TEvent}"/>, every <see cref="RefreshScheduler"/> refresh and every listener of the map
/// context's viewer and level, each timed by the view's class and what it heard. A handler's time is its own: what a handler inside it took
/// (a viewer change made from a turn's handler) is counted for that one. Nothing is timed between <see cref="Stop"/> and the next
/// <see cref="Start"/>; the main thread only, as the event bus.
/// </summary>
public static class HandlerTimes
{
    private static Dictionary<string, (int Calls, long Ticks)>? _times;
    private static long _inside; // ticks taken by the timed handlers that ran inside the one running

    /// <summary>One handler's share: the view's class and what it heard, how often it ran and its own time.</summary>
    public sealed record Share(string Handler, int Calls, double Milliseconds);

    /// <summary>Whether handlers are being timed.</summary>
    public static bool Collecting => _times is not null;

    /// <summary>Starts timing, from nothing.</summary>
    public static void Start() => (_times, _inside) = (new(StringComparer.Ordinal), 0);

    /// <summary>Stops timing and returns what ran since <see cref="Start"/>, the dearest first; empty when nothing was timed.</summary>
    public static IReadOnlyList<Share> Stop()
    {
        var times = _times;
        _times = null;
        return times is null
            ? []
            : [.. times.Select(t => new Share(t.Key, t.Value.Calls, Stopwatch.GetElapsedTime(0, t.Value.Ticks).TotalMilliseconds))
                .OrderByDescending(s => s.Milliseconds).ThenBy(s => s.Handler, StringComparer.Ordinal)];
    }

    /// <summary>Runs <paramref name="run"/>, timed as <paramref name="owner"/>'s handler of <paramref name="heard"/> while collecting.</summary>
    public static void Time(object? owner, string heard, Action run)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (_times is null)
        {
            run();
            return;
        }

        var outer = _inside;
        _inside = 0;
        var started = Stopwatch.GetTimestamp();
        try
        {
            run();
        }
        finally
        {
            var took = Stopwatch.GetTimestamp() - started;
            if (_times is { } times) // still collecting: a handler may have stopped it
            {
                var name = $"{Name(owner)} on {heard}";
                var (calls, ticks) = times.GetValueOrDefault(name);
                times[name] = (calls + 1, ticks + took - _inside);
            }

            _inside = outer + took;
        }
    }

    /// <summary>Calls every listener of a plain C# event, each timed as its own class's handler of <paramref name="heard"/> while collecting.</summary>
    public static void Raise(Action? listeners, string heard)
    {
        if (listeners is null)
        {
            return;
        }

        if (_times is null)
        {
            listeners();
            return;
        }

        foreach (var listener in listeners.GetInvocationList().Cast<Action>())
        {
            Time(Owner(listener), heard, listener);
        }
    }

    /// <summary>
    /// Whose handler a node's subscription is: the node's own class, or for a plain engine node (a composer's root) the class the handler was
    /// written in.
    /// </summary>
    public static object? Owner(Node node, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(handler);
        return node.GetType().Namespace == nameof(Godot) ? Owner(handler) : node;
    }

    /// <summary>The object a delegate belongs to: its target, or for a lambda the instance its closure captured, or else its declaring class.</summary>
    private static object? Owner(Delegate listener)
    {
        var type = listener.Method.DeclaringType;
        while (type is { DeclaringType: { } outer } && type.Name.StartsWith('<'))
        {
            type = outer; // a lambda's closure class: the class it was written in
        }

        return listener.Target is { } target && !target.GetType().Name.StartsWith('<') ? target : type;
    }

    private static string Name(object? owner) => owner switch
    {
        null => "?",
        Type type => type.Name,
        Node node => node.GetType().Name,
        _ => owner.GetType().Name,
    };
}
