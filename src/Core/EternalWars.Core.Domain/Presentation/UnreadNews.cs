using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The status line's news where people share a screen (hot-seat). A line shows at once only if the player at the screen is one it is for; each
/// other one it is for reads it on taking the screen. The status line holds one line, so only a player's latest unread news waits.
/// </summary>
public sealed class UnreadNews
{
    private readonly Dictionary<PlayerId, string> _unread = [];

    /// <summary>What visits brought to players who do not have the screen, in order (<see cref="TellVisit"/>). News never replaces it.</summary>
    private readonly Dictionary<PlayerId, List<string>> _visits = [];

    /// <summary>The news shown last.</summary>
    private string? _shown;

    /// <summary>
    /// Tells <paramref name="text"/> to <paramref name="readers"/>. True: show it now, as <paramref name="viewer"/>, whose view the screen shows
    /// (null: everyone's), may read it.
    /// </summary>
    public bool Tell(string text, IEnumerable<PlayerId> readers, PlayerId? viewer)
    {
        ArgumentNullException.ThrowIfNull(readers);
        var shows = viewer is null;
        foreach (var reader in readers)
        {
            if (reader == viewer)
            {
                _unread.Remove(reader);
                shows = true;
            }
            else
            {
                _unread[reader] = text;
            }
        }

        if (shows)
        {
            _shown = text;
        }

        return shows;
    }

    /// <summary>
    /// Tells <paramref name="reader"/> what a visit brought (<see cref="StatusLines"/>), behind news that still waits for them or is still on the
    /// bar, where <paramref name="message"/> is the latest: a turn may start with both. Returns the line to show now, null when it waits until
    /// they take the screen.
    /// </summary>
    public string? TellVisit(string text, PlayerId reader, PlayerId? viewer, string message)
    {
        if (viewer is null || reader == viewer)
        {
            return message == _shown ? $"{message} {text}" : text;
        }

        if (!_visits.TryGetValue(reader, out var waiting))
        {
            _visits[reader] = waiting = [];
        }

        if (!waiting.Contains(text))
        {
            waiting.Add(text);
        }

        return null;
    }

    /// <summary>
    /// What waited for <paramref name="player"/>, who takes the screen and has read it now: the news, then what visits brought. Null for none.
    /// </summary>
    public string? Take(PlayerId? player)
    {
        if (player is not { } reader)
        {
            return null;
        }

        List<string> lines = _unread.Remove(reader, out var news) ? [news] : [];
        if (_visits.Remove(reader, out var visits))
        {
            lines.AddRange(visits);
        }

        return lines.Count == 0 ? null : _shown = string.Join(' ', lines);
    }
}
