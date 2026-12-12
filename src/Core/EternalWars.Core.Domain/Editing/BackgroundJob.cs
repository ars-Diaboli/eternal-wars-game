namespace EternalWars.Core.Domain.Editing;

/// <summary>How the work of a <see cref="BackgroundJob{T}"/> ended: its result, or the exception it threw instead.</summary>
public readonly record struct JobOutcome<T>(T? Result, Exception? Failure);

/// <summary>
/// One piece of work at a time off the main thread, with a result inbox the main thread reads (ADR-540): the random map of the new-game
/// screen and of the editor's Generate tab. <see cref="Start"/> refuses while a request is waiting, so a screen never starts a second one;
/// the work gets its inputs by value and must not touch what the main thread changes. Its outcome (the result, or the exception the work
/// threw) waits in the inbox until the main thread takes it (<see cref="TryTake"/>, read each frame while <see cref="Running"/>).
/// <see cref="Cancel"/> gives the request up: its outcome is dropped when it arrives (the work itself runs to its end, unseen), and
/// <see cref="Start"/> may take a new one at once. Every member may be called from the main thread at any time; the work runs as the
/// start given to the constructor runs it.
/// </summary>
public sealed class BackgroundJob<T>
{
    private readonly Lock _gate = new();
    private readonly Action<Action> _start;

    /// <summary>The requests made so far: each has its number, so an outcome of one given up is told from the awaited one's.</summary>
    private int _requests;

    /// <summary>The number of the request awaited; 0 when none is.</summary>
    private int _awaited;

    /// <summary>The awaited request's outcome, once it has arrived and until it is taken.</summary>
    private JobOutcome<T>? _arrived;

    /// <summary>A job whose work runs as <paramref name="start"/> runs it: a task on the thread pool when left out (tests run it by hand).</summary>
    public BackgroundJob(Action<Action>? start = null) => _start = start ?? (work => Task.Run(work));

    /// <summary>A request was started and its outcome is neither taken nor given up yet.</summary>
    public bool Running
    {
        get
        {
            lock (_gate)
            {
                return _awaited != 0;
            }
        }
    }

    /// <summary>Starts <paramref name="work"/> unless a request is running; false (and nothing started) when one is.</summary>
    public bool Start(Func<T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        int request;
        lock (_gate)
        {
            if (_awaited != 0)
            {
                return false;
            }

            request = _awaited = ++_requests;
            _arrived = null;
        }

        _start(() => Run(request, work));
        return true;
    }

    /// <summary>The awaited request's outcome once it has arrived, taken out of the inbox: the job is idle again.</summary>
    public bool TryTake(out JobOutcome<T> outcome)
    {
        lock (_gate)
        {
            if (_arrived is { } arrived)
            {
                outcome = arrived;
                _arrived = null;
                _awaited = 0;
                return true;
            }
        }

        outcome = default;
        return false;
    }

    /// <summary>Gives the running request up: its outcome is dropped when it comes. Nothing running: nothing happens.</summary>
    public void Cancel()
    {
        lock (_gate)
        {
            _awaited = 0;
            _arrived = null;
        }
    }

    /// <summary>The work of request <paramref name="request"/>, on whatever thread the start chose; nothing it throws escapes.</summary>
    private void Run(int request, Func<T> work)
    {
        JobOutcome<T> outcome;
        try
        {
            outcome = new JobOutcome<T>(work(), null);
        }
        catch (Exception e)
        {
            outcome = new JobOutcome<T>(default, e);
        }

        lock (_gate)
        {
            if (request == _awaited)
            {
                _arrived = outcome;
            }
        }
    }
}
