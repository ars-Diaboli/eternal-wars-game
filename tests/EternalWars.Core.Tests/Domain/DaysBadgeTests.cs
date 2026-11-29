using EternalWars.Core.Domain.Cursors;
using Xunit;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The badge with the days a move takes on the route cursors (ADR-204).</summary>
public class DaysBadgeTests
{
    [Fact]
    public void Shows_only_a_route_of_two_days_or_more()
    {
        Assert.False(DaysBadge.Shows(GameCursor.Move));
        Assert.False(DaysBadge.Shows(new CursorChoice(GameCursor.Move, 1)));
        Assert.True(DaysBadge.Shows(new CursorChoice(GameCursor.Move, 2)));
        Assert.True(DaysBadge.Shows(new CursorChoice(GameCursor.Attack, 5)));
    }

    [Fact]
    public void One_digit_is_a_plate_with_a_rim_and_cut_corners()
    {
        var badge = DaysBadge.Layout(2);
        Assert.Equal(20, badge.GetLength(0)); // 7 font rows at twice the size, a 1 px rim and 2 px of plate above and below
        Assert.Equal(16, badge.GetLength(1));
        Assert.Equal(BadgePixel.Clear, badge[0, 0]);
        Assert.Equal(BadgePixel.Clear, badge[19, 15]);
        Assert.Equal(BadgePixel.Rim, badge[0, 5]);
        Assert.Equal(BadgePixel.Rim, badge[10, 0]);
        Assert.Equal(BadgePixel.Plate, badge[1, 1]);
        Assert.Equal(BadgePixel.Digit, badge[3, 5]); // the 2's top bar, its first font row
        Assert.Equal(BadgePixel.Plate, badge[3, 3]); // the font's empty top-left corner
    }

    [Fact]
    public void Two_digits_widen_the_badge_and_a_long_route_shows_the_most()
    {
        Assert.Equal(28, DaysBadge.Layout(12).GetLength(1)); // two 10 px digits, a 2 px gap and 3 px each side
        Assert.Equal(DaysBadge.MaxDays, DaysBadge.Shown(250));
        Assert.Equal(DaysBadge.Layout(99), DaysBadge.Layout(250));
    }

    [Fact]
    public void Every_digit_draws_strokes()
    {
        for (var days = 0; days <= 9; days++)
        {
            Assert.Contains(BadgePixel.Digit, DaysBadge.Layout(days).Cast<BadgePixel>());
        }
    }
}
