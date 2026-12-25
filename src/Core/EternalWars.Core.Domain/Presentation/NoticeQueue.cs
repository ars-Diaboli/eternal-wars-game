using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The cards that tell a player what a visit or the game's flow brought, one after another, each until it is read (ADR-687, ADR-754). A card
/// opens once the hero has walked there (<paramref name="afterWalk"/>, see <see cref="WalkPlayback.After"/>). From the move that brings it until
/// it is read the map waits (<see cref="HoldsMap"/>), so no further move can bring a second one. A player's unread cards stay for their next turn.
/// </summary>
public sealed class NoticeQueue<T>(Action<Action> afterWalk)
    where T : class
{
    private sealed class Entry(T card)
    {
        public T Card => card;

        /// <summary>The hero has walked to what the card tells of.</summary>
        public bool Arrived { get; set; }
    }

    private readonly Dictionary<PlayerId, Queue<Entry>> _unread = [];
    private int _heldBack;

    /// <summary>A question or a pause stands in front (ADR-687): no card shows, and the map is that question's to hold.</summary>
    public bool Covered { get; set; }

    /// <summary>Whether <paramref name="player"/> has a card to read, shown or not.</summary>
    public bool HasUnread(PlayerId player) => _unread.TryGetValue(player, out var queue) && queue.Count > 0;

    /// <summary>Whether the map takes no command from <paramref name="player"/>: a card is open, or the hero is on the way to it.</summary>
    public bool HoldsMap(PlayerId player) => !Covered && HasUnread(player);

    /// <summary>
    /// The card to show <paramref name="player"/> now, or null: none is unread, something covers it, or the walk to it still plays. An open card
    /// stays open while another person's hero walks (a simultaneous day).
    /// </summary>
    public T? Open(PlayerId player) =>
        !Covered && _heldBack == 0 && _unread.TryGetValue(player, out var queue) && queue.TryPeek(out var first) && first.Arrived ? first.Card : null;

    /// <summary>Adds a card for <paramref name="player"/>; <paramref name="arrived"/> runs once it may open.</summary>
    public void Add(PlayerId player, T card, Action arrived)
    {
        if (!_unread.TryGetValue(player, out var queue))
        {
            _unread[player] = queue = [];
        }

        var entry = new Entry(card);
        queue.Enqueue(entry);
        afterWalk(() =>
        {
            entry.Arrived = true;
            arrived();
        });
    }

    /// <summary>
    /// Holds every card back until the steps being shown have played (a turn may start while the computer's heroes still walk), then runs
    /// <paramref name="arrived"/>.
    /// </summary>
    public void AwaitWalk(Action arrived)
    {
        ArgumentNullException.ThrowIfNull(arrived);
        _heldBack++;
        afterWalk(() =>
        {
            _heldBack--;
            arrived();
        });
    }

    /// <summary><paramref name="player"/> has read <paramref name="card"/>; false when it is not the one open, so a double press never drops the next.</summary>
    public bool Read(PlayerId player, T card)
    {
        if (!ReferenceEquals(Open(player), card))
        {
            return false;
        }

        _unread[player].Dequeue();
        return true;
    }
}
