using Godot;

namespace EternalWars.Godot.Shared.Events;

/// <summary>
/// The one handler of the scene tree's <c>node_added</c> (ADR-543). The parts that look at every node entering the tree (the bevels behind
/// themed controls, the click under every button, the status bar's short tooltips) register here for the type they want, so a node crosses
/// from the engine into C# once, not once for each of them. Handlers are called in the order they were added, each for a node of its type
/// only; one may add or remove handlers while a node is handed round (the change counts from the next node), and one that throws leaves the
/// others their turn.
/// </summary>
public static class TreeWatch
{
    private static Entry[] _entries = [];
    private static bool _connected;

    /// <summary>Calls <paramref name="handler"/> for every <typeparamref name="T"/> that enters the scene tree from now on.</summary>
    public static void Add<T>(Action<T> handler)
        where T : Node
    {
        Connect();
        _entries = [.. _entries, new Entry(handler, node =>
        {
            if (node is T wanted)
            {
                handler(wanted);
            }
        })];
    }

    /// <summary>Stops calling <paramref name="handler"/> (a handler equal to one given to <see cref="Add{T}"/>: the same method of the same object).</summary>
    public static void Remove<T>(Action<T> handler)
        where T : Node
    {
        var at = Array.FindIndex(_entries, e => e.Handler.Equals(handler));
        if (at >= 0)
        {
            _entries = [.. _entries[..at], .. _entries[(at + 1)..]];
        }
    }

    private static void Connect()
    {
        if (!_connected && Engine.GetMainLoop() is SceneTree tree)
        {
            _connected = true;
            tree.NodeAdded += Dispatch;
        }
    }

    private static void Dispatch(Node node)
    {
        foreach (var entry in _entries) // the array of this moment: a handler's Add or Remove makes a new one
        {
            try
            {
                entry.Call(node);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                GD.PushError(exception.ToString()); // as Godot reports a signal handler's exception, and the next handler still runs
            }
        }
    }

    private sealed record Entry(Delegate Handler, Action<Node> Call);
}
