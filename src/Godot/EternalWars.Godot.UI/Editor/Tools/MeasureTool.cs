using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Editor.Tools;

/// <summary>
/// Measures the way between two tiles (U, ADR-283): the first click picks where a hero starts, and the route the game's pathfinding takes
/// follows the pointer from there; the second click keeps it. The route is drawn on the map as the game draws a hero's, by day; its steps,
/// cost and days for the movement points picked go to the status bar. A third click starts again. Nothing is edited.
/// </summary>
public sealed class MeasureTool(EditorToolContext context) : EditorTool(context)
{
    private int _points = MovementAllowance.NoArmyBase;
    private PlayerId _player = context.Editor.Scenario.Players[0].Id;
    private MapPosition? _from;
    private MapPosition? _to;

    /// <summary>Whether the second click kept the route: the pointer no longer moves its end.</summary>
    private bool _kept;

    public override string Id => "measure";

    public override string Name => Texts.Line("editor.tool.measure");

    public override UiIcon? Icon => UiIcon.ToolMeasure;

    public override Key? Shortcut => Key.U;

    public override string ClickHint => Texts.Line("editor.measure.hint");

    /// <summary>The player whose hero walks: the picked one, or the first when that player has left the map.</summary>
    private PlayerId Player => Editor.Scenario.HasPlayer(_player) ? _player : Editor.Scenario.Players[0].Id;

    public override void BuildOptions(ToolOptions options)
    {
        var points = new SpinBox
        {
            MinValue = MapMeasure.MinPoints, MaxValue = MapMeasure.MaxPoints, Step = 50, Value = _points,
            TooltipText = Texts.Line("editor.measure.points-tip", ("points", MovementAllowance.NoArmyBase)),
        };
        points.ValueChanged += v =>
        {
            _points = (int)v;
            Show(say: true);
        };
        options.Labelled(Texts.Line("editor.measure.points-day"), points);
        options.Choice(Texts.Line("editor.measure.player"), Editor.Scenario.Players.Select(p => (p.Name, p.Id)), Player, p =>
        {
            _player = p;
            Show(say: true);
        });
    }

    public override void Hover(MapPosition? tile)
    {
        if (_from is not null && !_kept && tile is { } to && to != _to)
        {
            _to = to;
            Show(say: true);
        }
    }

    public override void Press(MapPosition tile)
    {
        if (_from is null || _kept)
        {
            (_from, _to, _kept) = (tile, null, false);
            Show(say: false);
            Context.Say(Texts.Line("editor.measure.point-now"));
            return;
        }

        (_to, _kept) = (tile, true);
        Show(say: true);
    }

    public override void Refresh()
    {
        var map = Editor.Scenario.Map;
        if (_from is { } from && !map.Contains(from) || _to is { } to && !map.Contains(to))
        {
            Cancel(); // a resize or a crop left the measured tiles off the map
            return;
        }

        Show(say: _kept);
    }

    /// <summary>A route is started or kept: Escape drops it (ADR-290).</summary>
    public override bool IsBusy => _from is not null;

    public override void Abort()
    {
        Cancel();
        Context.Say(Texts.Line("editor.measure.dropped"));
    }

    public override void Cancel()
    {
        (_from, _to, _kept) = (null, null, false);
        Context.Marks?.ShowBrush(null);
        Context.Route?.Clear();
    }

    /// <summary>Outlines the start and draws the route to the end, if there is one; with <paramref name="say"/> the status bar tells its numbers.</summary>
    private void Show(bool say)
    {
        Context.Marks?.ShowBrush(_from is { } start ? [start] : null);
        if (_from is not { } from || _to is not { } to)
        {
            Context.Route?.Clear();
            return;
        }

        var route = MapMeasure.Route(Editor.Scenario, from, to, Player, _points);
        if (route is null)
        {
            Context.Route?.Clear();
        }
        else
        {
            Context.Route?.Show(route.Path);
        }

        if (say)
        {
            Context.Say(Describe(from, to, route));
        }
    }

    /// <summary>"Measure 3, 4 → 15, 4: 12 steps, 1500 points, 1 day at 1500 a day".</summary>
    private static string Describe(MapPosition from, MapPosition to, MeasuredRoute? route) =>
        Texts.Line("editor.measure.from-to", ("from", $"{from.X}, {from.Y}"), ("to", $"{to.X}, {to.Y}")) + " " + (route is null
            ? Texts.Line("editor.measure.no-route")
            : Texts.Line("editor.measure.route", ("steps", Texts.Plural("editor.measure.steps", route.Steps)), ("points", route.Cost),
                ("days", Texts.Plural("editor.measure.days", route.Days)), ("daily", route.DailyPoints)));
}
