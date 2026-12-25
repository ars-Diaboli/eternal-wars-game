using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.Shared.Events;

/// <summary>
/// Refreshes a view once for a burst of events: <see cref="Request"/> marks it out of date, and the refresh runs once, deferred to the end of the
/// frame, however many events asked for it (a recruit or a hero's step publishes several). Explicit refreshes (opening, a button) stay direct.
/// <see cref="OnlyWhileShown"/> also holds a refresh while the view is hidden, until it shows again.
/// </summary>
public sealed class RefreshScheduler(Node node, Action refresh)
{
    private bool _pending;
    private bool _stale;
    private CanvasItem? _shown;

    /// <summary>Refreshes at the end of this frame (once), unless the node is gone by then.</summary>
    public void Request()
    {
        if (_pending)
        {
            return;
        }

        _pending = true;
        Callable.From(Run).CallDeferred();
    }

    /// <summary>Requests a refresh on each <typeparamref name="TEvent"/> while the node is in the tree.</summary>
    public RefreshScheduler On<TEvent>(IEventSubscriber events)
        where TEvent : IEvent
    {
        node.SubscribeWhileInTree<TEvent>(events, _ => Request());
        return this;
    }

    /// <summary>Requests a refresh on each <typeparamref name="TEvent"/> that <paramref name="concerns"/> the view, while the node is in the tree.</summary>
    public RefreshScheduler On<TEvent>(IEventSubscriber events, Func<TEvent, bool> concerns)
        where TEvent : IEvent
    {
        node.SubscribeWhileInTree<TEvent>(events, e =>
        {
            if (!_pending && concerns(e))
            {
                Request();
            }
        });
        return this;
    }

    /// <summary>Requests a refresh when the language changes too, while the node is in the tree: for a view that is never opened anew (the map's HUD).</summary>
    public RefreshScheduler OnLanguage()
    {
        node.WhenLanguageChanges(Request);
        return this;
    }

    /// <summary>
    /// A refresh asked for while the view is hidden (a tab not shown) waits, and runs once when it shows again: a hidden view is not rebuilt for
    /// every change it would show (ADR-232).
    /// </summary>
    public RefreshScheduler OnlyWhileShown()
    {
        if (node is CanvasItem item && _shown is null)
        {
            _shown = item;
            item.VisibilityChanged += () =>
            {
                if (_stale && item.IsVisibleInTree())
                {
                    _stale = false;
                    Request();
                }
            };
        }

        return this;
    }

    private void Run()
    {
        _pending = false;
        if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree())
        {
            return;
        }

        if (_shown is { } item && !item.IsVisibleInTree())
        {
            _stale = true;
            return;
        }

        HandlerTimes.Time(node, "its refresh", refresh);
    }
}
