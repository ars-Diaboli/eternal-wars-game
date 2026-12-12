namespace EternalWars.Core.Domain.Cursors;

/// <summary>One pixel of a cursor's badge (<see cref="CursorBadge"/>).</summary>
public enum BadgePixel : byte
{
    /// <summary>Outside the badge: the cursor's own image shows.</summary>
    Clear,

    /// <summary>The dark plate behind the digits.</summary>
    Plate,

    /// <summary>The plate's light rim.</summary>
    Rim,

    /// <summary>A digit's light stroke.</summary>
    Digit,
}

/// <summary>
/// The badge with the days a move takes, which the game draws at the bottom right of the adventure map's route cursors (the horse and the
/// others that carry <see cref="CursorChoice.Days"/>) from the second day on (ADR-204; the cursor art has no numbers), drawn as every cursor
/// badge is (<see cref="CursorBadge"/>).
/// </summary>
public static class DaysBadge
{
    /// <summary>The most days the badge shows; a longer route shows this.</summary>
    public const int MaxDays = 99;

    /// <summary>Whether <paramref name="choice"/>'s cursor carries the badge: a route of two days or more.</summary>
    public static bool Shows(CursorChoice choice) => choice.Days >= 2;

    /// <summary>The number the badge shows for <paramref name="days"/>: at most <see cref="MaxDays"/>.</summary>
    public static int Shown(int days) => Math.Clamp(days, 0, MaxDays);

    /// <summary>The badge for <paramref name="days"/> (clamped by <see cref="Shown"/>) as pixels, indexed <c>[y, x]</c> from the top left.</summary>
    public static BadgePixel[,] Layout(int days) =>
        CursorBadge.Layout(Shown(days).ToString(System.Globalization.CultureInfo.InvariantCulture));
}
