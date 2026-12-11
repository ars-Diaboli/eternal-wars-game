using EternalWars.Core.Events;
using Godot;

namespace EternalWars.Godot.Shared.Events;

/// <summary>
/// Ties core event subscriptions to a node's lifetime so views never outlive their handlers
/// (and handlers never touch freed nodes).
/// </summary>
public static class NodeEventExtensions
{
    /// <summary>
    /// Subscribes the handler while the node is in the scene tree: now if it is in it, else when it enters; it is let go when the node leaves,
    /// and subscribed again if the node comes back. A node never added to the tree never holds the subscription (nor what its handler keeps alive).
    /// </summary>
    public static void SubscribeWhileInTree<TEvent>(this Node node, IEventSubscriber events, Action<TEvent> handler)
        where TEvent : IEvent
    {
        // Timed by the node's class and the event while a probe asks (HandlerTimes, ADR-521); called as it is otherwise.
        Action<TEvent> timed = e =>
        {
            if (HandlerTimes.Collecting)
            {
                HandlerTimes.Time(HandlerTimes.Owner(node, handler), typeof(TEvent).Name, () => handler(e));
            }
            else
            {
                handler(e);
            }
        };
        var subscription = node.IsInsideTree() ? events.Subscribe(timed) : null;
        node.TreeEntered += () => subscription ??= events.Subscribe(timed);
        node.TreeExiting += () =>
        {
            subscription?.Dispose();
            subscription = null;
        };
    }

    /// <summary>
    /// The same for a plain C# event (a <c>MapViewContext</c>'s): <paramref name="add"/> subscribes and <paramref name="remove"/> lets go, now if
    /// the node is in the tree, else when it enters; let go when it leaves, subscribed again if it comes back.
    /// </summary>
    public static void WhileInTree(this Node node, Action add, Action remove)
    {
        var subscribed = node.IsInsideTree();
        if (subscribed)
        {
            add();
        }

        node.TreeEntered += () =>
        {
            if (!subscribed)
            {
                subscribed = true;
                add();
            }
        };
        node.TreeExiting += () =>
        {
            if (subscribed)
            {
                subscribed = false;
                remove();
            }
        };
    }
}
