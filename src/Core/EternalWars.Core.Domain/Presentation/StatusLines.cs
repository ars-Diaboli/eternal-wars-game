using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The lines a visit leaves on the status bar in place of a card (<see cref="NoticeText.StatusLine"/>, ADR-754, ADR-762). Each is told once the
/// hero has walked there (<paramref name="afterWalk"/>, see <see cref="WalkPlayback.After"/>), at the end of that frame
/// (<paramref name="atFrameEnd"/>), so after the move's own line ("Arrived"). The bar holds one line: those that come at the same moment are told
/// as one, each once (<paramref name="tell"/>).
/// </summary>
public sealed class StatusLines(GameState state, Action<Action> afterWalk, Action<Action> atFrameEnd, Action<PlayerId, string> tell)
{
    private readonly List<(PlayerId Player, IEvent Event, string Line)> _due = [];

    /// <summary>
    /// Tells <paramref name="player"/> of <paramref name="e"/>; nobody when it is null (a person at another computer, a computer player). False
    /// when the event has no line.
    /// </summary>
    public bool Tell(PlayerId? player, IEvent e)
    {
        if (NoticeText.StatusLine(state, e) is not { } line)
        {
            return false;
        }

        if (player is { } reader)
        {
            afterWalk(() =>
            {
                _due.Add((reader, e, line));
                if (_due.Count == 1)
                {
                    atFrameEnd(TellDue);
                }
            });
        }

        return true;
    }

    private void TellDue()
    {
        var due = _due.ToList();
        _due.Clear();
        foreach (var lines in due.GroupBy(d => d.Player))
        {
            // Worded again: what a visit gives follows its event (a Mana Spring's mana). The first wording stays when the place or the hero is gone.
            tell(lines.Key, string.Join(' ', lines.Select(d => NoticeText.StatusLine(state, d.Event) ?? d.Line).Distinct()));
        }
    }
}
