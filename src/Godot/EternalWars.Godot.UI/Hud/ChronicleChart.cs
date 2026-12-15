using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// One end-of-game graph (ADR-490): each player's line in its colour over the game's days, a few round values up the side, the weeks along the
/// bottom and each line's last value at its end. Draws a <see cref="ChronicleSeries"/>; looks only.
/// </summary>
public partial class ChronicleChart : Control
{
    private const float Left = 58f;
    private const float Right = 16f;
    private const float Top = 10f;
    private const float Bottom = 22f;
    private const int Rows = 4;

    private ChronicleSeries? _series;
    private Func<ChronicleLine, Color> _colour = _ => Colors.White;

    public ChronicleChart()
    {
        CustomMinimumSize = UiSizes.Size(620, 220);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Shows <paramref name="series"/>, each line in its player's colour in <paramref name="state"/>.</summary>
    public void Display(GameState state, ChronicleSeries series)
    {
        _series = series;
        _colour = line => Palette.ForPlayer(state, line.Player);
        QueueRedraw();
    }

    internal static string Marker(int player) => (Math.Abs(player % 8)) switch
    {
        0 => "●", 1 => "◆", 2 => "■", 3 => "▲", 4 => "▼", 5 => "✦", 6 => "✚", _ => "○",
    };

    public override void _Draw()
    {
        if (_series is not { } series)
        {
            return;
        }

        var font = UiFonts.Body ?? ThemeDB.FallbackFont;
        var size = UiFonts.SmallSize;
        var area = new Rect2(Left, Top, Size.X - Left - Right, Size.Y - Top - Bottom);
        Vector2 At(int day, long value) => new(area.Position.X + (series.X(day) * area.Size.X), area.End.Y - (series.Y(value) * area.Size.Y));

        DrawRect(area, new Color(0, 0, 0, 0.25f));
        for (var row = 0; row <= Rows; row++)
        {
            var value = series.Ceiling * row / Rows;
            var y = area.End.Y - (area.Size.Y * row / Rows);
            DrawLine(new Vector2(area.Position.X, y), new Vector2(area.End.X, y), row == 0 ? UiTheme.Border : new Color(UiTheme.BorderDim, 0.5f), 1f);
            var text = Short(value);
            var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
            DrawString(font, new Vector2(area.Position.X - width - 6, y + (size * 0.35f)), text, HorizontalAlignment.Left, -1, size, UiTheme.TextQuiet);
        }

        // A tick at each week's first day, labelled with the week.
        for (var day = series.FirstDay; day <= series.LastDay; day++)
        {
            if ((day - 1) % 7 != 0)
            {
                continue;
            }

            var x = At(day, 0).X;
            DrawLine(new Vector2(x, area.End.Y), new Vector2(x, area.End.Y + 4), UiTheme.Border, 1f);
            var text = Texts.Line("chronicle.week-short", ("week", ((day - 1) / 7) + 1));
            var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
            DrawString(font, new Vector2(x - (width / 2), area.End.Y + 4 + size), text, HorizontalAlignment.Left, -1, size, UiTheme.TextQuiet);
        }

        foreach (var line in series.Lines.Where(l => l.Points.Count > 0))
        {
            var colour = _colour(line);
            var points = line.Points.Select(p => At(p.Day, p.Value)).ToArray();
            if (points.Length > 1)
            {
                DrawPolyline(points, new Color(0, 0, 0, 0.5f), 4f, antialiased: true);
                DrawPolyline(points, colour, 2f, antialiased: true);
            }

            foreach (var point in points)
            {
                var symbol = Marker(line.Player.Value);
                var offset = new Vector2(-font.GetStringSize(symbol, fontSize: UiFonts.CompactBodySize).X / 2, 5);
                DrawString(font, point + offset, symbol, fontSize: UiFonts.CompactBodySize, modulate: colour);
            }
        }
    }

    /// <summary>A value in few characters: 950, 12k, 3.4M.</summary>
    public static string Short(long value) => value switch
    {
        >= 10_000_000 => Text(value / 1_000_000) + "M",
        >= 1_000_000 => Text(value / 1_000_000.0) + "M",
        >= 10_000 => Text(value / 1000) + "k",
        >= 1000 => Text(value / 1000.0) + "k",
        _ => Text(value),
    };

    private static string Text(double value) => value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
}
