using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// One end-of-game graph (ADR-490): each player's line in its colour over the game's days, a few round values up the side, the weeks along the
/// bottom and each line's last value beside its player's name. Draws a <see cref="ChronicleSeries"/>; looks only.
/// </summary>
public partial class ChronicleChart : Control
{
    private const float Left = 58f;
    private const float Right = 244f;
    private const float Top = 14f;
    private const float Bottom = 30f;
    private const int Rows = 4;

    private ChronicleSeries? _series;
    private readonly VBoxContainer _legend = new()
    {
        AnchorLeft = 1, AnchorRight = 1, AnchorBottom = 1, OffsetLeft = -Right + UiSpacing.Section, OffsetRight = -UiSpacing.Gap,
        Alignment = BoxContainer.AlignmentMode.Center,
    };
    private Color[] _colours = [];

    public ChronicleChart()
    {
        CustomMinimumSize = UiSizes.Size(680, 230);
        _legend.AddThemeConstantOverride("separation", UiSpacing.Cell);
        AddChild(_legend);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Shows <paramref name="series"/>, each line in its player's colour in <paramref name="state"/>.</summary>
    public void Display(GameState state, ChronicleSeries series)
    {
        _series = series;
        _colours = series.Lines.Select(line => Palette.ForPlayer(state, line.Player).Lightened(0.18f)).ToArray();
        _legend.ClearChildren(detach: true);
        for (var index = 0; index < series.Lines.Count; index++)
        {
            var line = series.Lines[index];
            var name = state.GetPlayer(line.Player).Name;
            var row = new HBoxContainer();
            var marker = new Control { CustomMinimumSize = UiSizes.Square(18) };
            var slot = index;
            marker.Draw += () => DrawMarker(marker, slot, marker.Size / 2, _colours[slot]);
            row.AddChild(marker);
            row.AddChild(new Label
            {
                Text = name, TooltipText = name, MouseFilter = MouseFilterEnum.Pass,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            });
            row.AddChild(new Label { Text = Short(line.Last), TooltipText = $"{line.Last}", MouseFilter = MouseFilterEnum.Pass });
            _legend.AddChild(row);
        }

        QueueRedraw();
    }

    // Use the series order, independent of non-contiguous player ids. The symbols work without font fallbacks.
    private static void DrawMarker(CanvasItem canvas, int index, Vector2 centre, Color colour)
    {
        const float radius = 5;
        if (index % 8 is 0 or 7)
        {
            var solid = index % 8 == 0;
            canvas.DrawCircle(centre, radius, colour, filled: solid, width: solid ? -1 : 2, antialiased: true);
            return;
        }

        if (index % 8 is 5 or 6)
        {
            var arm = index % 8 == 5 ? new Vector2(4, 4) : new Vector2(0, 6);
            canvas.DrawLine(centre - arm, centre + arm, colour, 3, true);
            canvas.DrawLine(centre - arm.Orthogonal(), centre + arm.Orthogonal(), colour, 3, true);
            return;
        }

        var corners = index % 8 is 1 or 2 ? 4 : 3;
        var angle = (index % 8) switch { 2 => Mathf.Pi / 4, 4 => Mathf.Pi, _ => 0 };
        var points = new Vector2[corners];
        for (var i = 0; i < corners; i++)
        {
            points[i] = centre + (Vector2.Up.Rotated(angle + (Mathf.Tau * i / corners)) * 6);
        }

        canvas.DrawColoredPolygon(points, colour);
    }

    public override void _Draw()
    {
        if (_series is not { } series)
        {
            return;
        }

        var font = UiFonts.Body ?? ThemeDB.FallbackFont;
        var size = UiFonts.BodySize;
        var area = new Rect2(Left, Top, Size.X - Left - Right, Size.Y - Top - Bottom);
        Vector2 At(int day, long value) => new(area.Position.X + (series.X(day) * area.Size.X), area.End.Y - (series.Y(value) * area.Size.Y));

        DrawRect(area, new Color(0, 0, 0, 0.25f));
        var rows = series.Ceiling % Rows == 0 ? Rows : series.Ceiling % 2 == 0 ? 2 : 1;
        for (var row = 0; row <= rows; row++)
        {
            var value = series.Ceiling * row / rows;
            var y = area.End.Y - (area.Size.Y * row / rows);
            DrawLine(new Vector2(area.Position.X, y), new Vector2(area.End.X, y), row == 0 ? UiTheme.Border : new Color(UiTheme.BorderDim, 0.5f), 1f);
            var text = Short(value);
            var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
            DrawString(font, new Vector2(area.Position.X - width - 6, y + (size * 0.35f)), text, HorizontalAlignment.Left, -1, size, UiTheme.TextQuiet);
        }

        // Thin labels on long games. A game ending on its first day has just one real sample.
        var last = series.Lines.Max(l => l.Points.Count == 0 ? 0 : l.Points[^1].Day);
        var shortGame = last - series.FirstDay < 7;
        var step = Math.Max(1, Mathf.CeilToInt((series.LastDay - series.FirstDay) * 55f / (7 * area.Size.X)));
        for (var day = series.FirstDay; day <= last; day += 7 * step)
        {
            var x = At(day, 0).X;
            DrawLine(new Vector2(x, area.End.Y), new Vector2(x, area.End.Y + 4), UiTheme.Border, 1f);
            var text = shortGame ? Texts.Line("result.end-day", ("day", day)) : Texts.Line("chronicle.week-short", ("week", ((day - 1) / 7) + 1));
            var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
            DrawString(font, new Vector2(x - (width / 2), area.End.Y + 4 + size), text, HorizontalAlignment.Left, -1, size, UiTheme.TextQuiet);
        }

        if (shortGame && last > series.FirstDay)
        {
            DrawString(font, new Vector2(area.End.X - 80, area.End.Y + 4 + size), Texts.Line("result.end-day", ("day", last)),
                HorizontalAlignment.Right, 80, size, UiTheme.TextQuiet);
        }

        for (var index = 0; index < series.Lines.Count; index++)
        {
            var line = series.Lines[index];
            var colour = _colours[index];
            var points = line.Points.Select(p => At(p.Day, p.Value)).ToArray();
            if (points.Length > 1)
            {
                DrawPolyline(points, new Color(0, 0, 0, 0.5f), 4f, antialiased: true);
                DrawPolyline(points, colour, 2f, antialiased: true);
            }

            var previous = float.NegativeInfinity;
            foreach (var point in points)
            {
                if (point.X - previous >= 14 || point == points[^1])
                {
                    DrawMarker(this, index, point, colour);
                    previous = point.X;
                }
            }
        }
    }

    /// <summary>A value in few characters: 950, 12k, 3.4M.</summary>
    public static string Short(long value) => value switch
    {
        >= 10_000_000 => Texts.Line("chronicle.millions", ("number", Text(value / 1_000_000))),
        >= 1_000_000 => Texts.Line("chronicle.millions", ("number", Text(value / 1_000_000.0))),
        >= 10_000 => Texts.Line("common.thousands", ("number", Text(value / 1000))),
        >= 1000 => Texts.Line("common.thousands", ("number", Text(value / 1000.0))),
        _ => Text(value),
    };

    private static string Text(double value) => value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
}
