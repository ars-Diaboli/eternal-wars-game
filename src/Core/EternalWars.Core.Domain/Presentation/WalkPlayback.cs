namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The clock the map's views play the heroes' walks on (ADR-090). The rules finish a whole move at once; its steps then play one after another,
/// behind every hero's steps booked before them. What a visit opens waits here until the hero has walked there (<see cref="After"/>; ADR-465,
/// ADR-754).
/// </summary>
public sealed class WalkPlayback
{
    private readonly Queue<(double Due, Action Run)> _waiting = new();

    /// <summary>The clock in seconds: the frame time played so far.</summary>
    public double Now { get; private set; }

    /// <summary>When the last booked step ends.</summary>
    public double End { get; private set; }

    /// <summary>When the last booked step of a computer player's hero ends.</summary>
    public double ComputerEnd { get; private set; }

    /// <summary>When the last booked step starts.</summary>
    public double LastStepStart { get; private set; }

    /// <summary>
    /// Books a step of <paramref name="seconds"/> after every step booked before it, no earlier than <paramref name="earliest"/>; returns when it
    /// starts.
    /// </summary>
    public double Book(double earliest, double seconds, bool computer)
    {
        var start = Math.Max(earliest, End);
        LastStepStart = start;
        End = start + seconds;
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
    public void After(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (Now >= End)
        {
            action();
        }
        else
        {
            _waiting.Enqueue((End, action));
        }
    }

    /// <summary>Moves the clock on by a frame's time and runs what waited for the steps that have now played, in the order it was asked for.</summary>
    public void Advance(double seconds)
    {
        Now += seconds;
        while (_waiting.TryPeek(out var next) && next.Due <= Now)
        {
            _waiting.Dequeue();
            next.Run();
        }
    }
}
