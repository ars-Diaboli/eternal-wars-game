using EternalWars.Core.Domain.Decisions;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// When a view may show the pending question (ADR-754). The rules ask it the moment the move is made; the view shows it once the hero has walked
/// to what asks it. <paramref name="pending"/> is the question the game waits for now; <paramref name="afterWalk"/> runs an action once the walk
/// has played (<see cref="WalkPlayback.After"/>), or is null where no walk is shown.
/// </summary>
public sealed class ArrivingQuestion(Func<PendingDecision?> pending, Action<Action>? afterWalk = null)
{
    private PendingDecision? _reached;
    private PendingDecision? _ahead;

    /// <summary>Whether the pending question waits for a hero who is still walking to it.</summary>
    public bool IsAhead => _ahead is { } ahead && ReferenceEquals(ahead, pending());

    /// <summary>
    /// Whether there is nothing to wait for: no question is pending, or its hero has arrived. While the hero is still walking the answer is false,
    /// and <paramref name="arrived"/> runs once it is there.
    /// </summary>
    public bool Reached(Action arrived)
    {
        ArgumentNullException.ThrowIfNull(arrived);
        var question = pending();
        if (question is null)
        {
            (_reached, _ahead) = (null, null);
            return true;
        }

        if (question.Equals(_reached))
        {
            return true;
        }

        if (ReferenceEquals(question, _ahead))
        {
            return false;
        }

        _ahead = question;
        var waited = false;
        void Arrive()
        {
            if (!ReferenceEquals(_ahead, question))
            {
                return; // answered on the way, or another question took its place
            }

            (_reached, _ahead) = (question, null);
            if (waited)
            {
                arrived();
            }
        }

        if (afterWalk is null)
        {
            Arrive();
        }
        else
        {
            afterWalk(Arrive);
        }

        waited = true;
        return _ahead is null;
    }
}
