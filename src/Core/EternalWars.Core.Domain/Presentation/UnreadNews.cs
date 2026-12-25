using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The status line's news where people share a screen (hot-seat). A line shows at once only if the player at the screen is one it is for; each
/// other one it is for reads it on taking the screen. The status line holds one line, so only a player's latest unread news waits.
/// </summary>
public sealed class UnreadNews
{
    private readonly Dictionary<PlayerId, string> _unread = [];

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

        return shows;
    }

    /// <summary>The news that waited for <paramref name="player"/>, who takes the screen and has read it now; null for none.</summary>
    public string? Take(PlayerId? player) => player is { } reader && _unread.Remove(reader, out var text) ? text : null;
}
