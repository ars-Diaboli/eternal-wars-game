namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The clock the map's views play the heroes' walks on (ADR-090). A step plays behind every hero's steps booked before it, whether the rules
/// made a whole move at once (the computer's) or a step at a time (<see cref="HeroWalks"/>, ADR-761). What a visit opens waits here until the
/// hero has walked there (<see cref="After"/>; ADR-465, ADR-754).
/// </summary>
public sealed class WalkPlayback
{
    private readonly PriorityQueue<Action, (double Due, int Order)> _waiting = new();
    private int _asked;

    /// <summary>The clock in seconds: the frame time played so far.</summary>
    public double Now { get; private set; }

    /// <summary>When the last booked step ends; steps booked aside do not count.</summary>
    public double End { get; private set; }

    /// <summary>When the last booked step of a computer player's hero ends.</summary>
    public double ComputerEnd { get; private set; }

    /// <summary>When the last booked step starts.</summary>
    public double LastStepStart { get; private set; }

    /// <summary>When the last booked step ends, booked aside or not.</summary>
    public double LastStepEnd { get; private set; }

    /// <summary>
    /// Books a step of <paramref name="seconds"/> after every step booked before it, no earlier than <paramref name="earliest"/>; returns when it
    /// starts. With <paramref name="aside"/> it neither waits for the others nor holds them up: another person's hero that walks while this
    /// screen's player moves too (a simultaneous day).
    /// </summary>
    public double Book(double earliest, double seconds, bool computer, bool aside = false)
    {
        var start = aside ? earliest : Math.Max(earliest, End);
        LastStepStart = start;
        LastStepEnd = start + seconds;
        if (aside)
        {
            return start;
        }

        End = LastStepEnd;
        if (computer)
        {
            ComputerEnd = End;
        }

        return start;
    }

    /// <summary>
    /// Runs <paramref name="action"/> once the steps booked so far have played, at once when none is left. Steps booked later do not hold it back:
    /// on a simultaneous day another person's hero may go on walking.
    /// </summary>
    public void After(Action action) => At(End, action);

    /// <summary>Runs <paramref name="action"/> once the last booked step has played, which may have been booked aside.</summary>
    public void AfterLastStep(Action action) => At(LastStepEnd, action);

    private void At(double due, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (Now >= due)
        {
            action();
        }
        else
        {
            _waiting.Enqueue(action, (due, _asked++));
        }
    }

    /// <summary>Moves the clock on by a frame's time and runs what waited for the steps that have now played, in the order it was asked for.</summary>
    public void Advance(double seconds)
    {
        Now += seconds;
        while (_waiting.TryPeek(out var action, out var next) && next.Due <= Now)
        {
            _waiting.Dequeue();
            action();
        }
    }
}
